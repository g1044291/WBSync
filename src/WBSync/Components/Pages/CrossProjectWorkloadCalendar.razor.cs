using WBSync.Components.Shared;
using WBSync.Enums;
using WBSync.Helpers;
using WBSync.Models;

namespace WBSync.Components.Pages;

/// <summary>複数プロジェクトの実績を担当者ごとに合算して表示する稼働時間カレンダーのコードビハインド。読み取り専用。</summary>
public partial class CrossProjectWorkloadCalendar
{
    private readonly DateOnly _today = DateOnly.FromDateTime(DateTime.Today);
    private readonly ProjectSelection _selection = new("CrossProjectWorkloadCalendar.SelectedProjectIds");

    private List<WorkloadCalendarRow> _rows = [];

    /// <summary>日付列。データの読み込みが終わるまで、およびプロジェクトを選択していない間は空。</summary>
    private List<ChartColumn> _days = [];

    private bool _isHolidayModalOpen;
    private bool _isAssigneeModalOpen;

    /// <summary>次回描画後に今日の列へ中央スクロールし直す必要があるか。</summary>
    private bool _needsRecenter;

    /// <summary>カレンダーの表。表示していない間は <see langword="null"/>。</summary>
    private WorkloadCalendarGrid? _grid;

    #region Lifecycle

    /// <inheritdoc/>
    protected override async Task OnInitializedAsync()
    {
        _selection.Restore(await ProjectRepo.GetAllAsync());
        await ReloadAsync();
    }

    /// <summary>
    /// プロジェクトの選択を変えた後の描画で、今日の列が中央に来るよう横スクロールし直す。
    /// 画面を開いたときのスクロールは <see cref="WorkloadCalendarGrid"/> が初回描画時に行う。
    /// </summary>
    /// <param name="firstRender">初回描画かどうか。</param>
    /// <returns>非同期処理のタスク。</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_needsRecenter) return;
        _needsRecenter = false;
        if (_grid is not null)
            await _grid.CenterTodayAsync();
    }

    #endregion

    /// <summary>選択中プロジェクトの担当者・実績・全体休日を読み込み、行と日付列を作り直す。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task ReloadAsync()
    {
        if (_selection.SelectedIds.Count == 0)
        {
            _rows = [];
            _days = [];
            return;
        }

        var tasks = await TaskRepo.GetByProjectsAsync(_selection.SelectedIds);
        var assignees = await AssigneeRepo.GetByProjectsAsync(_selection.SelectedIds);
        var workLogs = await WorkLogRepo.GetByProjectsAsync(_selection.SelectedIds);
        var globalHolidays = (await GlobalHolidayRepo.GetAllAsync()).Select(h => h.Date).ToHashSet();

        var startDate = _selection.Projects
            .Where(p => _selection.SelectedIds.Contains(p.Id))
            .Min(p => p.StartDate);
        var (start, end) = WorkloadCalendarHelper.BuildDayRange(startDate, tasks, workLogs);
        _rows = WorkloadCalendarHelper.BuildRowsByName(assignees, workLogs);
        _days = GanttChartLayoutHelper.BuildColumns(ChartScale.Day, start, end, globalHolidays);
    }

    #region 操作

    /// <summary>プロジェクトの選択が変わったときに読み込み直し、再描画後に今日の列へ中央スクロールし直す。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task HandleSelectionChanged()
    {
        await ReloadAsync();
        _needsRecenter = true;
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

    #endregion
}
