using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using WBSync.Helpers;
using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Components.Pages;

/// <summary>担当者別稼働時間カレンダー画面のコードビハインド。</summary>
public partial class AssigneeWorkloadCalendar
{
    /// <summary>表示するプロジェクトID。</summary>
    [Parameter] public int ProjectId { get; set; }

    private string _projectName = string.Empty;
    private List<Assignee> _allAssignees = [];
    private readonly DateOnly _today = DateOnly.FromDateTime(DateTime.Today);
    private List<ChartColumn> _days = [];
    private Dictionary<(int AssigneeId, DateOnly Date), int> _minutesByAssigneeDate = [];
    private bool _initialScrollDone;

    /// <summary>担当者列（sticky）の幅（px）。<c>AssigneeWorkloadCalendar.razor.css</c> の <c>.cell-assignee</c> と一致させる。</summary>
    private const int AssigneeColumnWidth = 110;

    /// <summary>日付列1列の幅（px）。<c>AssigneeWorkloadCalendar.razor.css</c> の <c>.cell-day-header</c> / <c>.cell-value</c> と一致させる。</summary>
    private const int DayColumnWidth = 44;

    #region Lifecycle

    /// <inheritdoc/>
    protected override async Task OnInitializedAsync()
    {
        var projects = await ProjectRepo.GetAllAsync();
        var project = projects.FirstOrDefault(p => p.Id == ProjectId);
        if (project is null) { Nav.NavigateTo("/"); return; }
        _projectName = project.Name;

        var tasks = await TaskRepo.GetByProjectAsync(ProjectId);
        _allAssignees = await AssigneeRepo.GetByProjectAsync(ProjectId);
        var workLogs = await WorkLogRepo.GetByProjectAsync(ProjectId);

        var globalHolidays = (await GlobalHolidayRepo.GetAllAsync())
            .Select(h => DateOnly.TryParse(h.Date, out var d) ? d : (DateOnly?)null)
            .Where(d => d.HasValue)
            .Select(d => d!.Value)
            .ToHashSet();

        var (start, end) = BuildDayRange(project.StartDate, tasks, workLogs);
        _days = GanttChartLayoutHelper.BuildColumns(ChartScale.Day, start, end, globalHolidays);
        _minutesByAssigneeDate = BuildMinutesByAssigneeDate(workLogs);
    }

    /// <summary>
    /// 日付列が描画された後に一度だけ、今日の列が横方向の中央に来るようスクロールする。
    /// </summary>
    /// <param name="firstRender">初回描画かどうか。</param>
    /// <returns>非同期処理のタスク。</returns>
    /// <remarks>
    /// <see cref="OnInitializedAsync"/> の await 中に初回描画が走り、その時点ではデータ未読込のため、
    /// <paramref name="firstRender"/> ではなく日付列の有無とフラグで実行タイミングを判定する。
    /// </remarks>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_initialScrollDone || _days.Count == 0) return;
        _initialScrollDone = true;
        await JS.InvokeVoidAsync("centerHorizontalScroll", "calendar-scroll", GetTodayCenterOffset());
    }

    #endregion

    #region スクロール

    /// <summary>
    /// 今日の列を中央に表示するための基準位置（px）を算出する。
    /// 今日が表示範囲外の場合は範囲の先頭／末尾の列を基準にする（結果として左端／右端までスクロールされる）。
    /// </summary>
    /// <returns>
    /// <c>centerHorizontalScroll</c> に渡す位置（px）。担当者列（sticky）で隠れる分を除いた
    /// 日付列の可視領域の中央に今日の列が来るよう、担当者列幅の半分を加算している。
    /// </returns>
    private int GetTodayCenterOffset()
    {
        var index = Math.Clamp(_today.DayNumber - _days[0].Date.DayNumber, 0, _days.Count - 1);
        return AssigneeColumnWidth / 2 + index * DayColumnWidth + DayColumnWidth / 2;
    }

    #endregion

    #region 日付範囲・集計

    /// <summary>
    /// カレンダーに表示する日付範囲を算出する。
    /// プロジェクト開始日〜（タスク終了日の最大値＋30日）を基準とし、実績ログの記録日がその範囲外にある場合は範囲を広げる
    /// （入力漏れの把握という画面の目的上、記録済みの実績を必ず表示範囲に含めるため）。
    /// </summary>
    /// <param name="projectStartDate">プロジェクト開始日（yyyy-MM-dd 形式）。</param>
    /// <param name="tasks">プロジェクト内の全タスク。</param>
    /// <param name="workLogs">プロジェクト内の全実績ログ。</param>
    /// <returns>表示対象の開始日と終了日（いずれも表示範囲に含む）。</returns>
    private static (DateOnly Start, DateOnly End) BuildDayRange(string projectStartDate, List<WbsTask> tasks, List<WorkLog> workLogs)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var start = DateOnly.TryParse(projectStartDate, out var s) ? s : today;

        var endDates = tasks
            .Select(t => t.EndDate)
            .Where(d => !string.IsNullOrEmpty(d))
            .Select(d => DateOnly.TryParse(d, out var date) ? date : (DateOnly?)null)
            .Where(d => d.HasValue)
            .Select(d => d!.Value)
            .ToList();
        var end = (endDates.Count > 0 ? endDates.Max() : start).AddDays(30);

        var logDates = workLogs
            .Select(w => DateOnly.TryParse(w.Date, out var d) ? d : (DateOnly?)null)
            .Where(d => d.HasValue)
            .Select(d => d!.Value)
            .ToList();
        if (logDates.Count > 0)
        {
            var logMin = logDates.Min();
            var logMax = logDates.Max();
            if (logMin < start) start = logMin;
            if (logMax > end) end = logMax;
        }

        return (start, end);
    }

    /// <summary>担当者ID・日付ごとに実績（分）の合計を集計する。</summary>
    /// <param name="workLogs">プロジェクト内の全実績ログ。</param>
    /// <returns>(担当者ID, 日付) をキーとした分合計の辞書。担当者未割り当て（<see langword="null"/>）の実績は集計対象外。</returns>
    private static Dictionary<(int AssigneeId, DateOnly Date), int> BuildMinutesByAssigneeDate(List<WorkLog> workLogs)
    {
        var result = new Dictionary<(int, DateOnly), int>();
        foreach (var log in workLogs)
        {
            if (log.AssigneeId is not { } assigneeId) continue;
            if (!DateOnly.TryParse(log.Date, out var date)) continue;

            var key = (assigneeId, date);
            result[key] = result.GetValueOrDefault(key) + log.Minutes;
        }
        return result;
    }

    /// <summary>指定担当者・日付の実績（分）合計を取得する。</summary>
    /// <param name="assigneeId">担当者ID。</param>
    /// <param name="date">対象日。</param>
    /// <returns>実績（分）合計。記録がない場合は0。</returns>
    private int GetMinutes(int assigneeId, DateOnly date)
        => _minutesByAssigneeDate.GetValueOrDefault((assigneeId, date));

    #endregion

    #region 表示ヘルパー

    /// <summary>
    /// 日付列（ヘッダー・値セル共通）に適用する CSS クラス名を返す。
    /// 判定順序はガントチャートと同じく「今日」を「土日・全体共通休日」より優先する。
    /// </summary>
    /// <param name="col">対象の日付列。</param>
    /// <returns>CSS クラス名。該当なしの場合は空文字。</returns>
    private string GetDayClass(ChartColumn col)
    {
        if (col.Date == _today) return "col-today";
        if (col.IsWeekend || col.IsHoliday) return "col-weekend";
        return string.Empty;
    }

    #endregion

    #region ナビゲーション

    /// <summary>工数管理画面に戻る。</summary>
    private void GoBack() => Nav.NavigateTo($"/effort/{ProjectId}");

    #endregion
}
