using Microsoft.AspNetCore.Components;
using WBSync.Helpers;
using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Components.Pages;

/// <summary>担当者別稼働時間カレンダーのコードビハインド。ガントチャート画面の中央のカードに表示する。</summary>
public partial class AssigneeWorkloadCalendar
{
    /// <summary>表示するプロジェクトID。</summary>
    [Parameter, EditorRequired] public int ProjectId { get; set; }

    /// <summary>プロジェクト開始日。表示する日付範囲の算出に使う。</summary>
    [Parameter, EditorRequired] public DateOnly ProjectStartDate { get; set; }

    private readonly DateOnly _today = DateOnly.FromDateTime(DateTime.Today);
    private List<WorkloadCalendarRow> _rows = [];

    /// <summary>日付列。データの読み込みが終わるまでは空。</summary>
    private List<ChartColumn> _days = [];

    /// <inheritdoc/>
    protected override async Task OnInitializedAsync()
    {
        var tasks = await TaskRepo.GetByProjectAsync(ProjectId);
        var assignees = await AssigneeRepo.GetByProjectAsync(ProjectId);
        var workLogs = await WorkLogRepo.GetByProjectAsync(ProjectId);

        var globalHolidays = (await GlobalHolidayRepo.GetAllAsync())
            .Select(h => h.Date)
            .ToHashSet();

        var (start, end) = WorkloadCalendarHelper.BuildDayRange(ProjectStartDate, tasks, workLogs);
        _rows = WorkloadCalendarHelper.BuildRowsByAssignee(assignees, workLogs);
        _days = GanttChartLayoutHelper.BuildColumns(ChartScale.Day, start, end, globalHolidays);
    }
}
