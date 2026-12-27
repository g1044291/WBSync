using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using WBSync.Models;

namespace WBSync.Components.Shared;

/// <summary>
/// 稼働時間カレンダーの表（担当者×日付）。プロジェクト単位の稼働時間カレンダーと横断稼働時間カレンダーで共通に使う。
/// </summary>
/// <remarks>データの読み込みが終わってから描画すること（初回描画時に今日の列へスクロールするため）。</remarks>
public partial class WorkloadCalendarGrid
{
    /// <summary>担当者ごとの行（表示順）。</summary>
    [Parameter, EditorRequired] public IReadOnlyList<WorkloadCalendarRow> Rows { get; set; } = [];

    /// <summary>日付列（1日1列、日付順）。</summary>
    [Parameter, EditorRequired] public IReadOnlyList<ChartColumn> Days { get; set; } = [];

    /// <summary>今日の日付。</summary>
    [Parameter, EditorRequired] public DateOnly Today { get; set; }

    /// <summary>担当者列（sticky）の幅（px）。<c>WorkloadCalendarGrid.razor.css</c> の <c>.cell-assignee</c> と一致させる。</summary>
    private const int AssigneeColumnWidth = 110;

    /// <summary>日付列1列の幅（px）。<c>WorkloadCalendarGrid.razor.css</c> の <c>.cell-day-header</c> / <c>.cell-value</c> と一致させる。</summary>
    private const int DayColumnWidth = 44;

    /// <summary>初回描画後に一度だけ、今日の列が横方向の中央に来るようスクロールする。</summary>
    /// <param name="firstRender">初回描画かどうか。</param>
    /// <returns>非同期処理のタスク。</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
            await CenterTodayAsync();
    }

    /// <summary>今日の列が、担当者列を除いた可視領域の中央に来るよう横スクロールする。</summary>
    /// <returns>非同期処理のタスク。</returns>
    /// <remarks>
    /// 今日が表示範囲外の場合は範囲の先頭／末尾の列を基準にする（結果として左端／右端までスクロールされる）。
    /// 担当者列（sticky）で隠れる分を除いた中央に合わせるため、担当者列幅の半分を加算している。
    /// </remarks>
    private async Task CenterTodayAsync()
    {
        if (Days.Count == 0) return;
        var index = Math.Clamp(Today.DayNumber - Days[0].Date.DayNumber, 0, Days.Count - 1);
        var offset = AssigneeColumnWidth / 2 + index * DayColumnWidth + DayColumnWidth / 2;
        await JS.InvokeVoidAsync("centerHorizontalScroll", "calendar-scroll", offset);
    }

    /// <summary>
    /// 日付列（ヘッダー・値セル共通）に適用する CSS クラス名を返す。
    /// 判定順序はガントチャートと同じく「今日」を「土日・全体共通休日」より優先する。
    /// </summary>
    /// <param name="col">対象の日付列。</param>
    /// <returns>CSS クラス名。該当なしの場合は空文字。</returns>
    private string GetDayClass(ChartColumn col)
    {
        if (col.Date == Today) return "col-today";
        if (col.IsWeekend || col.IsHoliday) return "col-weekend";
        return string.Empty;
    }
}
