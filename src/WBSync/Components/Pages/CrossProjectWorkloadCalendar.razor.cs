using WBSync.Enums;
using WBSync.Helpers;
using WBSync.Models;

namespace WBSync.Components.Pages;

/// <summary>全プロジェクトの実績を担当者ごとに合算して表示する稼働時間カレンダーのコードビハインド。読み取り専用。</summary>
/// <remarks>表示する日付の範囲は未着手・進行中のプロジェクトで決め、その範囲内の実績は完了プロジェクトの分も合算する。</remarks>
public partial class CrossProjectWorkloadCalendar
{
    private readonly DateOnly _today = DateOnly.FromDateTime(DateTime.Today);

    private List<WorkloadCalendarRow> _rows = [];

    /// <summary>日付列。データの読み込みが終わるまで、および未着手・進行中のプロジェクトがない間は空。</summary>
    private List<ChartColumn> _days = [];

    /// <summary>未着手・進行中のプロジェクトがないときに表の代わりに表示するメッセージ。ある場合は <see langword="null"/>。</summary>
    private string? _emptyMessage;

    private bool _isHolidayModalOpen;
    private bool _isAssigneeModalOpen;

    /// <inheritdoc/>
    protected override Task OnInitializedAsync() => ReloadAsync();

    /// <summary>全プロジェクトの担当者・実績と全体休日を読み込み、行と日付列を作り直す。</summary>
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

        // 日付の範囲は未着手・進行中のプロジェクトだけで決める（古い完了プロジェクトで範囲が広がらないようにするため）
        var projectIds = projects.Select(p => p.Id).ToHashSet();
        var tasks = await TaskRepo.GetByProjectsAsync(projectIds);
        var activeWorkLogs = await WorkLogRepo.GetByProjectsAsync(projectIds);
        var globalHolidays = (await GlobalHolidayRepo.GetAllAsync()).Select(h => h.Date).ToHashSet();
        var (start, end) = WorkloadCalendarHelper.BuildDayRange(projects.Min(p => p.StartDate), tasks, activeWorkLogs);

        // 範囲内の実績は完了プロジェクトの分も合算する。完了プロジェクトの担当者は、範囲内に実績がある人だけを対象にする
        var allProjectIds = allProjects.Select(p => p.Id).ToList();
        var workLogs = (await WorkLogRepo.GetByProjectsAsync(allProjectIds))
            .Where(w => w.Date >= start && w.Date <= end)
            .ToList();
        var loggedAssigneeIds = workLogs.Select(w => w.AssigneeId).ToHashSet();
        var assignees = (await AssigneeRepo.GetByProjectsAsync(allProjectIds))
            .Where(a => projectIds.Contains(a.ProjectId) || loggedAssigneeIds.Contains(a.Id))
            .ToList();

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
