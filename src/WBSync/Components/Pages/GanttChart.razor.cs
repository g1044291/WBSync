using Microsoft.AspNetCore.Components;
using WBSync.Helpers;
using WBSync.Enums;
using WBSync.Models;
using WBSync.Services;

namespace WBSync.Components.Pages;

/// <summary>ガントチャート画面のコードビハインド。</summary>
public partial class GanttChart
{
    /// <summary>表示するプロジェクトID。</summary>
    [Parameter] public int ProjectId { get; set; }

    private string _projectName = string.Empty;
    private DateOnly _projectStartDate;
    /// <summary>プロジェクトのステータス。メニュー項目の切り替えに使う。</summary>
    private ProjectStatus _projectStatus = ProjectStatus.NotStarted;
    /// <summary>プロジェクトの完了／再開の確認ダイアログを表示中か。</summary>
    private bool _showStatusConfirm;
    private readonly DateOnly _today = DateOnly.FromDateTime(DateTime.Today);
    private List<TaskNode> _taskRoots = [];
    private List<WbsTask> _allTasks = [];
    private List<WbsTask> _allTasksWbsOrdered = [];
    private List<Assignee> _allAssignees = [];
    private Dictionary<int, string> _assigneeNames = [];
    private HashSet<DateOnly> _globalHolidays = [];
    private Dictionary<int, HashSet<DateOnly>> _assigneeHolidays = [];
    private HashSet<int> _warningTaskIds = [];
    /// <summary>タスクIDごとの付与タグ名（名前順）。タグのないタスクは含まない。</summary>
    private Dictionary<int, List<string>> _taskTags = [];
    private List<Tag> _projectTags = [];
    /// <summary>タグフィルターで選択中のタグ。<see langword="null"/> の場合は絞り込まない（すべて）。</summary>
    private Tag? _filterTag;
    private StatusMessage? _pageStatus;
    private bool _menuOpen;
    /// <summary>プロジェクトのマイルストーン（日付順）。タイムラインに◆マークと縦線で表示する。</summary>
    private List<Milestone> _milestones = [];

    #region モーダル状態

    /// <summary>マイルストーン管理モーダルを表示中か。</summary>
    private bool _isMilestoneModalOpen;
    private bool _isTaskModalOpen;
    private WbsTask? _taskModalTask;
    private int? _taskModalParentId;

    #endregion

    #region 右クリックメニュー状態

    private bool _ctxVisible;
    private double _ctxX;
    private double _ctxY;
    private TaskNode? _ctxNode;
    private bool _showCtxDeleteConfirm;

    private string _ctxDeleteMessage =>
        $"「{_ctxNode?.Task.Name}」およびその配下のタスクをすべて削除します。この操作は元に戻せません。";

    #endregion

    #region Chart scale & columns

    private ChartScale _scale = ChartScale.Day;
    private DateOnly _chartStart;
    private DateOnly _chartEnd;
    private List<ChartColumn> _chartColumns = [];

    #endregion

    #region Lifecycle

    /// <inheritdoc/>
    protected override async Task OnInitializedAsync()
    {
        var projects = await ProjectRepo.GetAllAsync();
        var project = projects.FirstOrDefault(p => p.Id == ProjectId);
        if (project is null) { Nav.NavigateTo("/"); return; }
        _projectName = project.Name;
        _projectStartDate = project.StartDate;
        _projectStatus = project.Status;

        var tasks = await TaskRepo.GetByProjectAsync(ProjectId);
        var assignees = await AssigneeRepo.GetByProjectAsync(ProjectId);
        _allAssignees = assignees;
        _assigneeNames = assignees.ToDictionary(a => a.Id, a => a.Name);
        _allTasks = tasks;
        _taskRoots = TaskTreeHelper.BuildTree(tasks);
        _allTasksWbsOrdered = TaskTreeHelper.GetAllNodesInDisplayOrder(_taskRoots).Select(n => n.Task).ToList();
        await LoadTagsAsync();

        var holidays = await GlobalHolidayRepo.GetAllAsync();
        _globalHolidays = holidays
            .Select(h => h.Date)
            .ToHashSet();

        await LoadAssigneeHolidaysAsync();
        _warningTaskIds = await ScheduleService.GetOverlappingTaskIdsAsync(ProjectId);
        _milestones = await MilestoneRepo.GetByProjectAsync(ProjectId);

        CalculateChartPeriod();
        _chartColumns = GanttChartLayoutHelper.BuildColumns(_scale, _chartStart, _chartEnd, _globalHolidays);
    }

    #endregion

    #region Scale management

    /// <summary>チャートのスケールを切り替える。</summary>
    /// <param name="scale">切り替え先のスケール。</param>
    private void SetScale(ChartScale scale)
    {
        _scale = scale;
        _chartColumns = GanttChartLayoutHelper.BuildColumns(_scale, _chartStart, _chartEnd, _globalHolidays);
    }

    #endregion

    #region Chart period

    /// <summary>
    /// チャートの表示期間をプロジェクト開始日・タスクの終了日・マイルストーンの日付から算出する。
    /// 開始はプロジェクト開始日（それより前のマイルストーンがあればその日）、
    /// 終了は最後のタスク終了日とマイルストーンの日付のうち遅いほうの30日後とする。
    /// </summary>
    private void CalculateChartPeriod()
    {
        _chartStart = _projectStartDate;
        if (_milestones.Count > 0 && _milestones.Min(m => m.Date) < _chartStart)
            _chartStart = _milestones.Min(m => m.Date);

        var endDates = TaskTreeHelper.GetAllLeafNodes(_taskRoots)
            .Select(n => n.Task.EndDate)
            .Where(d => d.HasValue)
            .Select(d => d!.Value)
            .Concat(_milestones.Select(m => m.Date))
            .ToList();

        var lastEndDate = endDates.Count > 0 ? endDates.Max() : _chartStart;
        _chartEnd = lastEndDate.AddDays(30);
    }

    #endregion

    #region 個人休日ロード

    /// <summary>全担当者の個人休日を読み込んで <see cref="_assigneeHolidays"/> に格納する。</summary>
    private async Task LoadAssigneeHolidaysAsync()
    {
        _assigneeHolidays = [];
        foreach (var assignee in _allAssignees)
        {
            var ah = await AssigneeHolidayRepo.GetEffectiveDatesByAssigneeAsync(assignee.Id);
            _assigneeHolidays[assignee.Id] = ah.ToHashSet();
        }
    }

    #endregion

    #region タグ

    /// <summary>
    /// プロジェクトのタグ一覧とタスクごとの付与タグを読み込む。
    /// 選択中のタグフィルターは名前で選び直し、タグが消えていた場合は「すべて」に戻す。
    /// </summary>
    private async Task LoadTagsAsync()
    {
        _projectTags = await TagRepo.GetByProjectAsync(ProjectId);
        _taskTags = await TagRepo.GetTagNamesByTaskAsync(ProjectId);
        _filterTag = _filterTag is null ? null : _projectTags.FirstOrDefault(t => t.Name == _filterTag.Name);
    }

    /// <summary>タグフィルターを切り替える。</summary>
    /// <param name="tag">選択されたタグ。<see langword="null"/> の場合は「すべて」。</param>
    private void SetFilterTag(Tag? tag)
    {
        _filterTag = tag;
    }

    #endregion

    #region 表示行

    /// <summary>
    /// ガントチャートに表示する行の一覧を構築する。展開状態とタグフィルターを反映し、
    /// 表示するタスクがない場合はメッセージ行を1行返す。
    /// </summary>
    /// <returns>表示行の一覧。</returns>
    private List<GanttRowItem> BuildRows()
    {
        var tagKeepSet = _filterTag is null
            ? null
            : TagFilterHelper.BuildKeepSet(_allTasks, _taskRoots, TagFilterHelper.BuildMatchedTaskIds(_allTasks, _taskTags, _filterTag.Name));
        var rows = TaskTreeHelper.GetVisibleNodes(_taskRoots, tagKeepSet)
            .Select(GanttRowItem (node) => new GanttTaskRowItem(node))
            .ToList();

        if (_taskRoots.Count == 0)
            rows.Add(new GanttGroupRowItem("empty", GanttGroupRowKind.Message, "タスクが登録されていません"));
        else if (rows.Count == 0)
            rows.Add(new GanttGroupRowItem("empty", GanttGroupRowKind.Message, "該当するタスクがありません"));
        return rows;
    }

    #endregion

    #region D&D 並び替え

    /// <summary>
    /// D&amp;D並び替えの完了時に呼び出され、兄弟タスクの表示順を DB に保存する。
    /// タグフィルターで一部の兄弟が非表示の場合、非表示の兄弟は元の位置に固定し、表示中の兄弟だけを並べ替える。
    /// </summary>
    /// <param name="taskIds">画面上に表示されている兄弟タスクIDの新しい順序。</param>
    /// <returns>非同期処理のタスク。</returns>
    private async Task OnSortOrderChanged(int[] taskIds)
    {
        var orderedIds = MergeSiblingOrder(taskIds);
        for (var i = 0; i < orderedIds.Count; i++)
            await TaskRepo.UpdateSortOrderAsync(orderedIds[i], i);

        _allTasks = await TaskRepo.GetByProjectAsync(ProjectId);
        _taskRoots = TaskTreeHelper.BuildTree(_allTasks);
    }

    /// <summary>
    /// 表示中の兄弟タスクの新しい順序を、非表示の兄弟を含む全兄弟の順序に反映する。
    /// 表示中の兄弟が占めていた位置に新しい順序で詰め直し、非表示の兄弟の位置は変えない。
    /// </summary>
    /// <param name="visibleTaskIds">画面上に表示されている兄弟タスクIDの新しい順序。</param>
    /// <returns>全兄弟タスクIDの新しい順序。兄弟を特定できない場合は <paramref name="visibleTaskIds"/> をそのまま返す。</returns>
    private List<int> MergeSiblingOrder(int[] visibleTaskIds)
    {
        var first = _allTasks.FirstOrDefault(t => visibleTaskIds.Length > 0 && t.Id == visibleTaskIds[0]);
        if (first is null) return [.. visibleTaskIds];

        var visibleSet = visibleTaskIds.ToHashSet();
        var queue = new Queue<int>(visibleTaskIds);
        return _allTasks
            .Where(t => t.ParentId == first.ParentId)
            .OrderBy(t => t.SortOrder)
            .Select(t => visibleSet.Contains(t.Id) && queue.Count > 0 ? queue.Dequeue() : t.Id)
            .ToList();
    }

    #endregion

    #region ナビゲーション・操作

    /// <summary>プロジェクト一覧に戻る。</summary>
    private void GoBack() => Nav.NavigateTo("/");

    /// <summary>ハンバーガーメニューの開閉を切り替える。</summary>
    private void ToggleMenu() => _menuOpen = !_menuOpen;

    /// <summary>ハンバーガーメニューを閉じる。</summary>
    private void CloseMenu() => _menuOpen = false;

    /// <summary>メニューからダッシュボード画面へ遷移する。</summary>
    private void HandleMenuDashboard()
    {
        _menuOpen = false;
        GoToDashboard();
    }

    /// <summary>メニューから工数管理画面へ遷移する。</summary>
    private void HandleMenuEffort()
    {
        _menuOpen = false;
        GoToEffort();
    }

    /// <summary>メニューから担当者設定画面へ遷移する。</summary>
    private void HandleMenuAssignees()
    {
        _menuOpen = false;
        GoToAssignees();
    }

    /// <summary>メニューからマイルストーン管理モーダルを開く。</summary>
    private void HandleMenuMilestones()
    {
        _menuOpen = false;
        _isMilestoneModalOpen = true;
    }

    /// <summary>
    /// マイルストーンが追加・編集・削除されたとき、表示中のマイルストーンを差し替え、チャートの表示期間と列を作り直す。
    /// タスクのスケジュールは再計算しない。
    /// </summary>
    /// <param name="milestones">最新のマイルストーン一覧（日付順）。</param>
    private void HandleMilestonesChanged(List<Milestone> milestones)
    {
        _milestones = milestones;
        CalculateChartPeriod();
        _chartColumns = GanttChartLayoutHelper.BuildColumns(_scale, _chartStart, _chartEnd, _globalHolidays);
    }

    /// <summary>メニューからプロジェクトの完了／再開の確認ダイアログを表示する。</summary>
    private void HandleMenuChangeStatus()
    {
        _menuOpen = false;
        _showStatusConfirm = true;
    }

    /// <summary>
    /// 確認ダイアログでOKが押されたとき、プロジェクトのステータスを切り替える。
    /// 完了の場合は「進行中」に戻し、それ以外の場合は「完了」にする。
    /// </summary>
    private async Task HandleStatusConfirm()
    {
        _showStatusConfirm = false;
        var newStatus = _projectStatus == ProjectStatus.Completed ? ProjectStatus.InProgress : ProjectStatus.Completed;
        try
        {
            var updated = await ProjectRepo.UpdateStatusAsync(ProjectId, newStatus);
            _projectStatus = updated.Status;
        }
        catch (Exception ex)
        {
            _pageStatus = StatusMessage.Error($"ステータスの変更に失敗しました: {ex.InnerException?.Message ?? ex.Message}");
        }
    }

    /// <summary>担当者設定画面に遷移する。</summary>
    private void GoToAssignees() => Nav.NavigateTo($"/assignees/{ProjectId}");

    /// <summary>工数管理画面に遷移する。</summary>
    private void GoToEffort() => Nav.NavigateTo($"/effort/{ProjectId}");

    /// <summary>ダッシュボード画面に遷移する。</summary>
    private void GoToDashboard() => Nav.NavigateTo($"/dashboard/{ProjectId}");

    /// <summary>ルートへのタスク追加モーダルを開く。</summary>
    private void AddTask()
    {
        _taskModalTask = null;
        _taskModalParentId = null;
        _isTaskModalOpen = true;
    }

    /// <summary>タスク行（タスク一覧のセル）のダブルクリック時にタスク編集モーダルを開く。</summary>
    /// <param name="node">ダブルクリックされたタスクノード。</param>
    private void OnTaskRowDoubleClick(TaskNode node)
    {
        _taskModalTask = node.Task;
        _taskModalParentId = null;
        _isTaskModalOpen = true;
    }

    #endregion

    #region 右クリックメニュー

    /// <summary>右クリックメニューを表示する。</summary>
    /// <param name="args">右クリックされたタスクノードと位置。</param>
    private void ShowContextMenu(GanttRowContextMenuArgs args)
    {
        _ctxX = args.ClientX;
        _ctxY = args.ClientY;
        _ctxNode = args.Node;
        _ctxVisible = true;
    }

    /// <summary>右クリックメニューを閉じる。</summary>
    private void CloseContextMenu() => _ctxVisible = false;

    /// <summary>選択中タスクの子タスク追加モーダルを開く。</summary>
    private void AddChildTask()
    {
        CloseContextMenu();
        _taskModalTask = null;
        _taskModalParentId = _ctxNode!.Task.Id;
        _isTaskModalOpen = true;
    }

    /// <summary>選択中タスクと同階層へのタスク追加モーダルを開く。</summary>
    private void AddSiblingTask()
    {
        CloseContextMenu();
        _taskModalTask = null;
        _taskModalParentId = _ctxNode!.Task.ParentId;
        _isTaskModalOpen = true;
    }

    /// <summary>右クリックメニューからタスク削除の確認ダイアログを表示する。</summary>
    private void ShowCtxDeleteConfirm()
    {
        _ctxVisible = false;
        _showCtxDeleteConfirm = true;
    }

    /// <summary>タスク削除の確認ダイアログで「削除」が押されたときの処理。</summary>
    private async Task HandleCtxDeleteConfirm()
    {
        if (_ctxNode is null) return;
        _showCtxDeleteConfirm = false;
        try
        {
            await TaskRepo.DeleteAsync(_ctxNode.Task.Id);
            _ctxNode = null;
            await ReloadTasksAsync();
        }
        catch (Exception ex)
        {
            _ctxNode = null;
            _pageStatus = StatusMessage.Error($"削除に失敗しました: {ex.InnerException?.Message ?? ex.Message}");
        }
    }

    /// <summary>タスク編集モーダルを閉じる。</summary>
    private void HandleTaskModalClose() => _isTaskModalOpen = false;

    /// <summary>タスク保存完了時にリストを更新する。</summary>
    /// <param name="_">保存されたタスク（未使用）。</param>
    private async Task HandleTaskSaved(WbsTask _)
    {
        _isTaskModalOpen = false;
        await ReloadTasksAsync();
    }

    /// <summary>タスク削除完了時にリストを更新する。</summary>
    /// <param name="_">削除されたタスクID（未使用）。</param>
    private async Task HandleTaskDeleted(int _)
    {
        _isTaskModalOpen = false;
        await ReloadTasksAsync();
    }

    /// <summary>タスク一覧・チャート列を再読み込みする。</summary>
    private async Task ReloadTasksAsync()
    {
        _allTasks = await TaskRepo.GetByProjectAsync(ProjectId);
        _taskRoots = TaskTreeHelper.BuildTree(_allTasks);
        _allTasksWbsOrdered = TaskTreeHelper.GetAllNodesInDisplayOrder(_taskRoots).Select(n => n.Task).ToList();
        await LoadTagsAsync();
        _warningTaskIds = await ScheduleService.GetOverlappingTaskIdsAsync(ProjectId);
        CalculateChartPeriod();
        _chartColumns = GanttChartLayoutHelper.BuildColumns(_scale, _chartStart, _chartEnd, _globalHolidays);
    }

    #endregion

    #region ツリー操作

    /// <summary>ノードの展開・折り畳みを切り替える。</summary>
    /// <param name="node">対象ノード。</param>
    private void ToggleExpand(TaskNode node)
    {
        node.IsExpanded = !node.IsExpanded;
    }

    #endregion
}
