using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using WBSync.Enums;
using WBSync.Helpers;
using WBSync.Models;

namespace WBSync.Components.Gantt;

/// <summary>
/// ガントチャート本体（タスク一覧＋タイムライン）。ガントチャート画面と横断ビューで共通に使う。
/// 1行＝タスク一覧のセル＋タイムラインのセルで構成し、縦横のスクロールを1つのスクロール領域で行う。
/// タスク一覧のセルは <c>position: sticky</c> で左に固定する。
/// </summary>
public partial class GanttView : IAsyncDisposable
{
    /// <summary>
    /// タスク一覧の幅の最大値（px）。最小値はタスク名列の最小幅＋境界線で、JS 側で算出する
    /// （幅に収まらない列は JS が右側から順に非表示にする）。
    /// </summary>
    private const int TaskListMaxWidth = 1200;

    [Inject] private IJSRuntime JS { get; set; } = null!;

    /// <summary>表示する行の一覧（表示順）。</summary>
    [Parameter, EditorRequired] public IReadOnlyList<GanttRowItem> Rows { get; set; } = [];

    /// <summary>タイムラインの列一覧。</summary>
    [Parameter, EditorRequired] public IReadOnlyList<ChartColumn> Columns { get; set; } = [];

    /// <summary>タイムラインのスケール。</summary>
    [Parameter] public ChartScale Scale { get; set; } = ChartScale.Day;

    /// <summary>チャート表示開始日。タスクバーの位置計算の基準。</summary>
    [Parameter] public DateOnly ChartStart { get; set; }

    /// <summary>今日の日付。今日の列の色分けと自動スクロールに使う。</summary>
    [Parameter] public DateOnly Today { get; set; }

    /// <summary>担当者IDから担当者名への対応表。</summary>
    [Parameter] public IReadOnlyDictionary<int, string> AssigneeNames { get; set; } = new Dictionary<int, string>();

    /// <summary>タスクIDごとの付与タグ名。<see langword="null"/> の場合はタグを表示しない。</summary>
    [Parameter] public IReadOnlyDictionary<int, List<string>>? TaskTags { get; set; }

    /// <summary>
    /// 警告アイコン（担当者の稼働日重複・子タスクの見積工数超過）を表示するか。
    /// </summary>
    [Parameter] public bool ShowWarnings { get; set; }

    /// <summary>同一担当者の別タスクと稼働日が重複しているタスクのID。<see cref="ShowWarnings"/> のときのみ使う。</summary>
    [Parameter] public IReadOnlySet<int>? WarningTaskIds { get; set; }

    /// <summary>担当者IDごとの個人休日。<see langword="null"/> の場合は個人休日を色分けしない。</summary>
    [Parameter] public IReadOnlyDictionary<int, HashSet<DateOnly>>? AssigneeHolidays { get; set; }

    /// <summary>
    /// 編集操作（D&amp;D並び替え・右クリックメニュー・ダブルクリック編集）を有効にするか。
    /// 初回描画時の値で並び替えの可否を決めるため、途中で切り替えない。
    /// </summary>
    [Parameter] public bool Editable { get; set; }

    /// <summary>タスク一覧のセルがダブルクリックされたときに呼ばれる（<see cref="Editable"/> のときのみ）。</summary>
    [Parameter] public EventCallback<TaskNode> OnRowDoubleClick { get; set; }

    /// <summary>タスク一覧のセルが右クリックされたときに呼ばれる（<see cref="Editable"/> のときのみ）。</summary>
    [Parameter] public EventCallback<GanttRowContextMenuArgs> OnRowContextMenu { get; set; }

    /// <summary>展開／折りたたみボタンが押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback<TaskNode> OnToggleExpand { get; set; }

    /// <summary>
    /// D&amp;D並び替えが完了したときに、画面上に表示されている兄弟タスクIDの新しい順序を渡して呼ばれる
    /// （<see cref="Editable"/> のときのみ）。
    /// </summary>
    [Parameter] public EventCallback<int[]> OnSortOrderChanged { get; set; }

    /// <summary>
    /// タイムラインに表示するマイルストーン。<see langword="null"/> または空の場合は、
    /// 時間軸ヘッダーのマイルストーン段を表示しない。
    /// </summary>
    [Parameter] public IReadOnlyList<Milestone>? Milestones { get; set; }

    /// <summary>時間軸ヘッダー上段のセル一覧。<see cref="Columns"/> と <see cref="Scale"/> から構築する。</summary>
    private List<ChartHeaderGroup> HeaderGroups { get; set; } = [];

    /// <summary>
    /// 描画するマイルストーンの一覧（日付順）。<see cref="Milestones"/> のうちタイムラインの範囲内のものから構築する。
    /// </summary>
    private List<MilestoneMark> MilestoneMarks { get; set; } = [];

    private ElementReference _rootElement;
    private ElementReference _scrollElement;
    private ElementReference _rowsElement;
    private ElementReference _splitterElement;
    private ElementReference _hscrollElement;
    private IJSObjectReference? _module;
    private DotNetObjectReference<GanttView>? _dotNetRef;

    #region Lifecycle

    /// <summary>パラメーターの変更に合わせて時間軸ヘッダー上段のセル一覧とマイルストーンの表示位置を作り直す。</summary>
    protected override void OnParametersSet()
    {
        HeaderGroups = GanttChartLayoutHelper.BuildHeaderGroups(Scale, Columns);
        MilestoneMarks = BuildMilestoneMarks();
    }

    /// <summary>
    /// 初回描画後に JS モジュールを読み込み、スプリッター・横スクロールバー・並び替えを初期化して今日の列へスクロールする。
    /// 2回目以降の描画後は、担当者列の幅と横スクロールバーを描画内容に合わせて更新する。
    /// </summary>
    /// <param name="firstRender">初回描画かどうか。</param>
    /// <returns>非同期処理のタスク。</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _module = await JS.InvokeAsync<IJSObjectReference>("import", "./Components/Gantt/GanttView.razor.js");
            _dotNetRef = DotNetObjectReference.Create(this);
            await _module.InvokeVoidAsync("init", _rootElement, _scrollElement, _rowsElement, _splitterElement,
                _hscrollElement, _dotNetRef, Editable, TaskListMaxWidth);
            await CenterTodayAsync();
            return;
        }

        if (_module is not null)
            await _module.InvokeVoidAsync("refresh", _rootElement);
    }

    /// <summary>JS 側の並び替え・イベントを破棄し、JS モジュールと .NET オブジェクト参照を解放する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try
            {
                await _module.InvokeVoidAsync("dispose", _rootElement);
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // WebView が既に破棄されている場合は後始末不要
            }
        }
        _dotNetRef?.Dispose();
    }

    #endregion

    #region スクロール

    /// <summary>
    /// 今日の列が、表示領域からタスク一覧の幅を除いたタイムラインの見えている部分の中央に来るよう横スクロールする。
    /// 列がない場合、JS モジュールの読み込み前の場合は何もしない。
    /// </summary>
    /// <returns>非同期処理のタスク。</returns>
    public async Task CenterTodayAsync()
    {
        if (_module is null || Columns.Count == 0) return;
        var todayOffset = GanttChartLayoutHelper.GetPixelOffset(Scale, ChartStart, Today)
                          + GanttChartLayoutHelper.GetColumnWidth(Scale) / 2;
        await _module.InvokeVoidAsync("centerTimeline", _scrollElement, todayOffset);
    }

    #endregion

    #region D&D 並び替え

    /// <summary>SortableJS からドロップ完了時に呼ばれ、<see cref="OnSortOrderChanged"/> をページへ通知する。</summary>
    /// <param name="taskIds">画面上に表示されている兄弟タスクIDの新しい順序。</param>
    /// <returns>非同期処理のタスク。</returns>
    [JSInvokable]
    public Task NotifySortOrderChanged(int[] taskIds) => OnSortOrderChanged.InvokeAsync(taskIds);

    #endregion

    #region マイルストーン

    /// <summary>
    /// <see cref="Milestones"/> から描画するマイルストーンの一覧を構築する。
    /// 位置はマイルストーンの日付の中央とし、タイムラインの範囲外（左端より前・右端より後）のものは含めない。
    /// </summary>
    /// <returns>描画するマイルストーンの一覧（日付順）。マイルストーンがない場合は空。</returns>
    private List<MilestoneMark> BuildMilestoneMarks()
    {
        if (Milestones is not { Count: > 0 } || Columns.Count == 0) return [];

        var timelineWidth = Columns.Count * GanttChartLayoutHelper.GetColumnWidth(Scale);
        var marks = new List<MilestoneMark>();
        foreach (var milestone in Milestones.OrderBy(m => m.Date))
        {
            var left = GanttChartLayoutHelper.GetDateCenterOffset(Scale, ChartStart, milestone.Date);
            if (left < 0 || left > timelineWidth) continue;
            marks.Add(new MilestoneMark(
                milestone,
                FormattableString.Invariant($"left:{left:F1}px"),
                $"{milestone.Date:yyyy/MM/dd} {milestone.Name}"));
        }
        return marks;
    }

    #endregion

    #region 表示ヘルパー

    /// <summary>タイムラインの1列分の幅を CSS 変数 --gantt-col-width として設定するインラインスタイルを返す。</summary>
    /// <returns>"--gantt-col-width: 32px" 形式のインラインスタイル。</returns>
    private string GetColumnWidthStyle()
        => FormattableString.Invariant($"--gantt-col-width: {GanttChartLayoutHelper.GetColumnWidth(Scale)}px");

    /// <summary>ヘッダーのタイムライン列に適用する CSS クラス名を返す。</summary>
    /// <param name="col">対象チャート列。</param>
    /// <returns>CSS クラス名。該当なしの場合は空文字。</returns>
    private string GetColumnClass(ChartColumn col)
        => GanttChartLayoutHelper.GetColumnCssClass(Scale, col, Today)
           + (GanttChartLayoutHelper.IsHeaderGroupStart(Scale, col) ? " col-group-start" : "");

    /// <summary>タスク行に表示する担当者名を返す。</summary>
    /// <param name="node">対象タスクノード。</param>
    /// <returns>担当者名。親タスク・未割り当て・不明の場合は "-"。</returns>
    private string GetAssigneeName(TaskNode node)
        => !node.HasChildren && node.Task.AssigneeId is { } id && AssigneeNames.TryGetValue(id, out var name) ? name : "-";

    /// <summary>タスクに付与されたタグ名を返す。</summary>
    /// <param name="node">対象タスクノード。</param>
    /// <returns>タグ名の一覧。タグを表示しない場合・タグがない場合は <see langword="null"/>。</returns>
    private IReadOnlyList<string>? GetTagNames(TaskNode node)
        => TaskTags is not null && TaskTags.TryGetValue(node.Task.Id, out var names) ? names : null;

    /// <summary>担当者の稼働日重複の警告を表示するかを返す。</summary>
    /// <param name="node">対象タスクノード。</param>
    /// <returns>警告を表示する設定で、末端タスクに重複がある場合は <see langword="true"/>。</returns>
    private bool HasOverlapWarning(TaskNode node)
        => ShowWarnings && !node.HasChildren && WarningTaskIds is not null && WarningTaskIds.Contains(node.Task.Id);

    /// <summary>行の担当者の個人休日を返す。</summary>
    /// <param name="node">対象タスクノード。</param>
    /// <returns>個人休日の集合。親タスク・未割り当て・色分けしない場合は <see langword="null"/>。</returns>
    private IReadOnlySet<DateOnly>? GetPersonalHolidays(TaskNode node)
        => !node.HasChildren && node.Task.AssigneeId is { } id && AssigneeHolidays is not null
           && AssigneeHolidays.TryGetValue(id, out var holidays) ? holidays : null;

    #endregion
}
