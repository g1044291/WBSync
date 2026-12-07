using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using WBSync.Helpers;
using WBSync.Models;

namespace WBSync.Components.Shared;

/// <summary>
/// 日別実績を1日1行の横棒で描画するグラフ。横軸の目盛りは日別実績の最大値のみから算出する。
/// 親要素の高さいっぱいに広がり、収まらない行はグラフ内で縦スクロールする。
/// </summary>
public partial class DailyActualChart
{
    /// <summary>描画する日別データ点（日付昇順・1日ごと）。</summary>
    [Parameter] public List<ProgressChartPoint> Points { get; set; } = [];

    /// <summary>今日の日付。該当する行を強調表示する。</summary>
    [Parameter] public DateOnly Today { get; set; }

    /// <summary>
    /// 担当者ごとの表示色。この順番で棒を左から積み上げる。
    /// 担当者IDが <see langword="null"/> の項目は、担当者が未設定または一覧にない実績の色として使う。
    /// </summary>
    [Parameter] public List<AssigneeColor> AssigneeColors { get; set; } = [];

    /// <summary>全体共通休日の日付一覧。該当する行を土日と同じ色で表示する。</summary>
    [Parameter] public IReadOnlySet<DateOnly> GlobalHolidays { get; set; } = new HashSet<DateOnly>();

    /// <summary>JS Interop（初期表示時の自動スクロール）に使用する。</summary>
    [Inject] private IJSRuntime JS { get; set; } = default!;

    /// <summary>日別実績の行を並べる縦スクロール領域（<c>.daily-body</c>）。</summary>
    private ElementReference _bodyElement;

    /// <summary>初期表示時の今日の行への自動スクロールを実行済みの場合は <see langword="true"/>。</summary>
    private bool _initialScrollDone;

    private List<double> _ticks = [];
    private double _axisMax = 1;
    private List<AssigneeColor> _legendItems = [];
    private Dictionary<int, AssigneeColor> _colorById = [];
    private AssigneeColor _unassigned = new(null, AssigneeColorHelper.UnassignedName, AssigneeColorHelper.UnassignedColor);

    /// <summary>パラメーター変更時に横軸の目盛り・凡例を再計算する。</summary>
    protected override void OnParametersSet()
    {
        var maxValue = Points.Select(p => p.DailyActual).DefaultIfEmpty(0).Max();
        _ticks = ProgressChartHelper.BuildAxisTicks(maxValue);
        _axisMax = _ticks[^1];

        _colorById = AssigneeColors
            .Where(c => c.AssigneeId.HasValue)
            .ToDictionary(c => c.AssigneeId!.Value);
        _unassigned = AssigneeColors.FirstOrDefault(c => c.AssigneeId is null)
                      ?? new(null, AssigneeColorHelper.UnassignedName, AssigneeColorHelper.UnassignedColor);

        var usedKeys = Points
            .SelectMany(p => p.DailyActualByAssignee)
            .Select(s => ResolveColor(s.AssigneeId))
            .ToHashSet();
        _legendItems = AssigneeColors.Append(_unassigned).Distinct().Where(usedKeys.Contains).ToList();
    }

    /// <summary>
    /// 行が描画された後に一度だけ、今日の行が日別実績グラフの縦方向の中央に来るようグラフ内をスクロールする。
    /// 今日が横軸の範囲外の場合、または行がすべて表示領域に収まる場合はスクロールしない。
    /// </summary>
    /// <param name="firstRender">初回描画かどうか。</param>
    /// <returns>非同期処理のタスク。</returns>
    /// <remarks>
    /// データ点が渡される前に描画される場合に備え、<paramref name="firstRender"/> ではなくデータ点の有無とフラグで実行タイミングを判定する。
    /// スクロールはグラフ内（<c>.daily-body</c>）のみとし、ページ全体はスクロールさせない。
    /// </remarks>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_initialScrollDone || Points.Count == 0) return;
        _initialScrollDone = true;
        if (!Points.Any(p => p.Date == Today)) return;
        await JS.InvokeVoidAsync("centerChildVertically", _bodyElement, ".row-today");
    }

    /// <summary>担当者IDから表示色の項目を求める。一覧にない担当者・未設定は「担当者なし」とする。</summary>
    /// <param name="assigneeId">担当者ID。</param>
    /// <returns>表示色の項目。</returns>
    private AssigneeColor ResolveColor(int? assigneeId)
        => assigneeId is { } id && _colorById.TryGetValue(id, out var color) ? color : _unassigned;

    /// <summary>1日分の日別実績を、凡例の順番に並べた担当者ごとの積み上げ区間に変換する。</summary>
    /// <param name="point">データ点。</param>
    /// <returns>表示色と人日の組（凡例の順。同じ色にまとめられる担当者は合算する）。</returns>
    private List<(AssigneeColor Color, double PersonDays)> BuildStack(ProgressChartPoint point)
    {
        var sums = point.DailyActualByAssignee
            .GroupBy(s => ResolveColor(s.AssigneeId))
            .ToDictionary(g => g.Key, g => g.Sum(s => s.PersonDays));
        return _legendItems
            .Where(sums.ContainsKey)
            .Select(c => (c, sums[c]))
            .ToList();
    }

    /// <summary>
    /// 行に適用する CSS クラス名を返す。
    /// 判定順序はガントチャートと同じく「今日」を「土日・全体共通休日」より優先する。
    /// </summary>
    /// <param name="date">行の日付。</param>
    /// <returns>今日は <c>row-today</c>、土日・全体共通休日は <c>row-holiday</c>、それ以外は空文字。</returns>
    private string GetRowClass(DateOnly date)
    {
        if (date == Today) return "row-today";
        if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday || GlobalHolidays.Contains(date)) return "row-holiday";
        return string.Empty;
    }

    /// <summary>行のツールチップ文字列（日付と担当者ごとの内訳）を作成する。</summary>
    /// <param name="point">データ点。</param>
    /// <param name="stack">その日の積み上げ区間。</param>
    /// <returns>改行区切りのツールチップ文字列。</returns>
    private static string BuildTooltip(ProgressChartPoint point, List<(AssigneeColor Color, double PersonDays)> stack)
    {
        var lines = new List<string> { point.Date.ToString("yyyy/MM/dd (ddd)") };
        lines.AddRange(stack.Select(s => $"{s.Color.Name}: {PersonDayHelper.FormatWorkDays(s.PersonDays)}人日"));
        return string.Join("\n", lines);
    }

    /// <summary>値（人日）から横軸上の位置（トラック幅に対する割合）を算出する。</summary>
    /// <param name="value">値（人日）。</param>
    /// <returns>0〜100 の割合（%）。</returns>
    private double Percent(double value) => Math.Clamp(value / _axisMax * 100, 0, 100);

    /// <summary>目盛りラベルの位置揃え用クラスを返す。両端のラベルがトラックからはみ出さないようにする。</summary>
    /// <param name="tick">目盛り値。</param>
    /// <returns>先頭は左揃え、末尾は右揃え、それ以外は中央揃えのクラス名。</returns>
    private string ScaleLabelClass(double tick)
        => tick <= 0 ? "scale-first" : tick >= _axisMax ? "scale-last" : "";

    /// <summary>style 属性値用に数値をカルチャ非依存でフォーマットする。</summary>
    /// <param name="value">数値。</param>
    /// <returns>小数第2位までの文字列。</returns>
    private static string F(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
