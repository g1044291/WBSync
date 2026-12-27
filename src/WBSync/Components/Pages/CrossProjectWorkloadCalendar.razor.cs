using WBSync.Enums;
using WBSync.Helpers;
using WBSync.Models;

namespace WBSync.Components.Pages;

/// <summary>未着手・進行中の全プロジェクトの実績を担当者ごとに合算して表示する稼働時間カレンダーのコードビハインド。読み取り専用。</summary>
public partial class CrossProjectWorkloadCalendar
{
    private readonly DateOnly _today = DateOnly.FromDateTime(DateTime.Today);

    private List<WorkloadCalendarRow> _rows = [];

    /// <summary>日付列。データの読み込みが終わるまで、および対象のプロジェクトがない間は空。</summary>
    private List<ChartColumn> _days = [];

    /// <summary>対象のプロジェクトがないときに表の代わりに表示するメッセージ。対象がある場合は <see langword="null"/>。</summary>
    private string? _emptyMessage;

    private bool _isHolidayModalOpen;
    private bool _isAssigneeModalOpen;

    /// <inheritdoc/>
    protected override Task OnInitializedAsync() => ReloadAsync();

    /// <summary>未着手・進行中の全プロジェクトの担当者・実績と全体休日を読み込み、行と日付列を作り直す。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task ReloadAsync()
    {
        var allProjects = await ProjectRepo.GetAllAsync();
        var projects = allProjects.Where(p => p.Status != ProjectStatus.Completed).ToList();
        if (projects.Count == 0)
        {
            _emptyMessage = allProjects.Count > 0
                ? "未着手・進行中のプロジェクトがありません（完了したプロジェクトは表示されません）"
                : "プロジェクトが登録されていません";
            return;
        }

        var projectIds = projects.Select(p => p.Id).ToList();
        var tasks = await TaskRepo.GetByProjectsAsync(projectIds);
        var assignees = await AssigneeRepo.GetByProjectsAsync(projectIds);
        var workLogs = await WorkLogRepo.GetByProjectsAsync(projectIds);
        var globalHolidays = (await GlobalHolidayRepo.GetAllAsync()).Select(h => h.Date).ToHashSet();

        var (start, end) = WorkloadCalendarHelper.BuildDayRange(projects.Min(p => p.StartDate), tasks, workLogs);
        _rows = WorkloadCalendarHelper.BuildRowsByName(assignees, workLogs);
        _days = GanttChartLayoutHelper.BuildColumns(ChartScale.Day, start, end, globalHolidays);
    }

    /// <summary>休日設定モーダルを閉じ、変更後の全体休日で表示を更新する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task HandleHolidayModalClose()
    {
        _isHolidayModalOpen = false;
        await ReloadAsync();
    }

    /// <summary>担当者設定モーダルを閉じ、変更後の担当者で表示を更新する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task HandleAssigneeModalClose()
    {
        _isAssigneeModalOpen = false;
        await ReloadAsync();
    }
}
