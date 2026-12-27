using Microsoft.AspNetCore.Components;
using Microsoft.Maui.Storage;
using WBSync.Components.Gantt;
using WBSync.Helpers;
using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Components.Pages;

/// <summary>複数プロジェクトを横断して表示するWBS画面のコードビハインド。読み取り専用。</summary>
public partial class CrossProjectView
{
    private const string SelectedProjectIdsPreferenceKey = "CrossProjectView.SelectedProjectIds";

    private readonly DateOnly _today = DateOnly.FromDateTime(DateTime.Today);

    private List<Project> _allProjects = [];
    private HashSet<int> _selectedProjectIds = [];

    /// <summary>保存済みの選択IDのうち、完了プロジェクトのため選択肢から除外しているもの。保存時に書き戻し、再開時に選択状態を復元できるようにする。</summary>
    private HashSet<int> _hiddenSelectedProjectIds = [];

    /// <summary>完了プロジェクトが1件以上存在するか（空データ時のメッセージ切り替えに使用）。</summary>
    private bool _hasCompletedProjects;
    private List<ProjectGroup> _groups = [];
    private Dictionary<int, string> _assigneeNames = [];
    /// <summary>担当者IDからバーの色への対応表。同じ名前の担当者はプロジェクトが違っても同じ色にする。</summary>
    private Dictionary<int, string> _barColors = [];
    private HashSet<DateOnly> _globalHolidays = [];
    private Dictionary<int, IReadOnlySet<DateOnly>> _assigneeHolidays = [];

    #region 負荷・警告の表示データ

    /// <summary>
    /// 担当者IDから、同じ名前の担当者を代表する担当者IDへの対応表。
    /// 担当者はプロジェクトごとに登録されるため、負荷・重複は代表のIDにまとめて数える。
    /// </summary>
    private Dictionary<int, int> _personIds = [];
    /// <summary>担当者名ごとの表示色（担当者名順）。担当者IDは代表のID。末尾は「担当者なし」。</summary>
    private List<AssigneeColor> _assigneeColors = [];
    /// <summary>左メニューに表示するプロジェクトの進捗。</summary>
    private List<ProgressItem> _projectProgresses = [];
    /// <summary>同一担当者の別タスク（他のプロジェクトを含む）と稼働日が重複しているタスクのIDと重複日数。</summary>
    private Dictionary<int, int> _overlapDays = [];
    /// <summary>先行タスクの終了日以前に開始するタスクのIDと、その先行タスクの情報。</summary>
    private Dictionary<int, PredecessorConflict> _predecessorConflicts = [];
    private List<GanttAlert> _alerts = [];
    /// <summary>見出しの下に表示する、要対応の件数の要約。プロジェクトを選択していない間は空。</summary>
    private string _summaryText = string.Empty;
    private List<DailyLoad> _dailyLoads = [];
    private List<AssigneeLoad> _assigneeLoads = [];
    private string _loadPeriodLabel = string.Empty;

    #endregion

    #region モーダル状態

    private bool _isHolidayModalOpen;
    private bool _isAssigneeModalOpen;

    /// <summary>
    /// 初期表示時に担当者設定モーダルを開くかどうか（クエリ文字列 <c>assigneeSettings</c>）。
    /// グローバル担当者詳細画面から戻ったときにモーダルを開き直すために使用する。
    /// </summary>
    [SupplyParameterFromQuery(Name = "assigneeSettings")]
    public bool OpenAssigneeSettings { get; set; }

    #endregion

    private List<string> _assigneeFilterOptions = [];
    private string? _filterAssigneeName;

    private ChartScale _scale = ChartScale.Day;
    private DateOnly _chartStart;
    private DateOnly _chartEnd;
    private List<ChartColumn> _chartColumns = [];

    /// <summary>次回描画後にチャートを今日の位置へ中央スクロールし直す必要があるか。</summary>
    private bool _needsRecenter;

    /// <summary>ガントチャート本体。プロジェクトを選択していない間は <see langword="null"/>。</summary>
    private GanttView? _ganttView;

    #region Lifecycle

    /// <inheritdoc/>
    protected override async Task OnInitializedAsync()
    {
        _isAssigneeModalOpen = OpenAssigneeSettings;

        // 完了プロジェクトは選択対象から除外する（保存済みの選択IDは消さず、表示対象の絞り込みのみ行う）
        var projects = await ProjectRepo.GetAllAsync();
        _allProjects = projects.Where(p => p.Status != ProjectStatus.Completed).ToList();
        _hasCompletedProjects = projects.Count > _allProjects.Count;

        var savedIds = LoadSelectedProjectIds();
        _hiddenSelectedProjectIds = projects
            .Where(p => p.Status == ProjectStatus.Completed && savedIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToHashSet();
        _selectedProjectIds = savedIds;
        _selectedProjectIds.IntersectWith(_allProjects.Select(p => p.Id));

        await LoadGlobalHolidaysAsync();
        await ReloadAsync();
    }

    /// <summary>
    /// プロジェクトの選択を変えた後の描画で、今日の列が中央に来るよう横スクロールし直す。
    /// 画面を開いたときのスクロールは <see cref="GanttView"/> が初回描画時に行う。
    /// </summary>
    /// <param name="firstRender">初回描画かどうか。</param>
    /// <returns>非同期処理のタスク。</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_needsRecenter) return;
        _needsRecenter = false;
        if (_ganttView is not null)
            await _ganttView.CenterTodayAsync();
    }

    #endregion

    #region データ読み込み

    /// <summary>全体休日を読み込む。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task LoadGlobalHolidaysAsync()
        => _globalHolidays = (await GlobalHolidayRepo.GetAllAsync()).Select(h => h.Date).ToHashSet();

    /// <summary>
    /// 選択中プロジェクトのタスクツリー・担当者・個人休日・チャート期間を読み込み直す。
    /// 折りたたんでいた親タスクは折りたたんだままにする。
    /// </summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task ReloadAsync()
    {
        if (_selectedProjectIds.Count == 0)
        {
            _groups = [];
            _assigneeNames = [];
            _barColors = [];
            _assigneeHolidays = [];
            _personIds = [];
            _assigneeColors = [];
            _assigneeFilterOptions = [];
            _filterAssigneeName = null;
            _chartColumns = [];
            _projectProgresses = [];
            _alerts = [];
            _summaryText = string.Empty;
            return;
        }

        var tasks = await TaskRepo.GetByProjectsAsync(_selectedProjectIds);
        var assignees = await AssigneeRepo.GetByProjectsAsync(_selectedProjectIds);
        _assigneeNames = assignees.ToDictionary(a => a.Id, a => a.Name);
        _assigneeFilterOptions = assignees.Select(a => a.Name).Distinct().OrderBy(n => n, StringComparer.Ordinal).ToList();
        var personIdByName = assignees.GroupBy(a => a.Name).ToDictionary(g => g.Key, g => g.Min(a => a.Id));
        _personIds = assignees.ToDictionary(a => a.Id, a => personIdByName[a.Name]);
        _assigneeColors = AssigneeColorHelper.BuildColors(_assigneeFilterOptions.Select(name => (personIdByName[name], name)));
        var colorByPersonId = _assigneeColors
            .Where(c => c.AssigneeId is not null)
            .ToDictionary(c => c.AssigneeId!.Value, c => c.Color);
        _barColors = assignees.ToDictionary(a => a.Id, a => colorByPersonId[_personIds[a.Id]]);

        _assigneeHolidays = [];
        foreach (var assignee in assignees)
            _assigneeHolidays[assignee.Id] = (await AssigneeHolidayRepo.GetEffectiveDatesByAssigneeAsync(assignee.Id)).ToHashSet();

        if (_filterAssigneeName is not null && !_assigneeFilterOptions.Contains(_filterAssigneeName))
            _filterAssigneeName = null;

        var collapsedIds = _groups
            .SelectMany(g => TaskTreeHelper.GetAllNodesInDisplayOrder(g.Roots))
            .Where(n => !n.IsExpanded)
            .Select(n => n.Task.Id)
            .ToHashSet();
        var tasksByProject = tasks.GroupBy(t => t.ProjectId).ToDictionary(g => g.Key, g => g.ToList());
        _groups = _allProjects
            .Where(p => _selectedProjectIds.Contains(p.Id))
            .Select(p =>
            {
                var projectTasks = tasksByProject.GetValueOrDefault(p.Id, []);
                return new ProjectGroup(p, projectTasks, TaskTreeHelper.BuildTree(projectTasks));
            })
            .ToList();
        foreach (var node in _groups.SelectMany(g => TaskTreeHelper.GetAllNodesInDisplayOrder(g.Roots)))
            if (collapsedIds.Contains(node.Task.Id))
                node.IsExpanded = false;

        CalculateChartPeriod(tasks);
        BuildColumns();
    }

    /// <summary>現在のスケールと表示期間でチャートの列を作り直し、負荷・警告の表示データも列に合わせて更新する。</summary>
    private void BuildColumns()
    {
        _chartColumns = GanttChartLayoutHelper.BuildColumns(_scale, _chartStart, _chartEnd, _globalHolidays);
        UpdateInsights();
    }

    /// <summary>
    /// 選択中の全プロジェクトを合計して、予定の重複・先行タスクとの前後関係・要対応・日ごとの負荷・担当者の負荷・プロジェクトの進捗を計算し直す。
    /// 同じ名前の担当者は同一人物として合算する。
    /// </summary>
    private void UpdateInsights()
    {
        var leafTasksByGroup = _groups
            .Select(g => (g.Project, Tasks: TaskSummaryHelper.GetLeafTasks(g.Roots)))
            .ToList();
        var leafTasks = leafTasksByGroup.SelectMany(x => x.Tasks).ToList();

        // 稼働日は各プロジェクトの担当者の個人休日で求め、その後で同じ名前の担当者にまとめる
        var allocations = WorkloadHelper.BuildAllocations(leafTasks, _globalHolidays, _assigneeHolidays)
            .Where(a => _personIds.ContainsKey(a.AssigneeId))
            .Select(a => a with { AssigneeId = _personIds[a.AssigneeId] })
            .ToList();
        var counts = WorkloadHelper.CountByDay(allocations);
        var projectNames = _groups.ToDictionary(g => g.Project.Id, g => g.Project.Name);

        _overlapDays = WorkloadHelper.BuildOverlapDays(allocations, counts);
        // 先行後続関係はプロジェクト単位で閉じているため、プロジェクトごとに求めてまとめる
        _predecessorConflicts = _groups
            .SelectMany(g => PredecessorConflictHelper.BuildConflicts(g.Roots))
            .ToDictionary(c => c.Key, c => c.Value);
        _alerts = WorkloadHelper.BuildAlerts(
            leafTasks, allocations, counts, _assigneeColors, _assigneeNames, _today, projectNames);
        _summaryText = WorkloadHelper.BuildSummaryText(leafTasks, _alerts.Count, _today);
        _dailyLoads = _scale == ChartScale.Day
            ? WorkloadHelper.BuildDailyLoads(_chartColumns, counts, _assigneeColors)
            : [];

        var personHolidays = _assigneeHolidays
            .GroupBy(h => _personIds[h.Key])
            .ToDictionary(g => g.Key, IReadOnlySet<DateOnly> (g) => g.SelectMany(h => h.Value).ToHashSet());
        var window = WorkloadHelper.BuildLoadWindow(_today, _globalHolidays);
        _assigneeLoads = WorkloadHelper.BuildAssigneeLoads(window, counts, _assigneeColors, personHolidays);
        _loadPeriodLabel = WorkloadHelper.FormatLoadPeriod(window);

        _projectProgresses = leafTasksByGroup
            .Select(x => new ProgressItem(x.Project.Name, (int)Math.Round(TaskSummaryHelper.CalcProgress(x.Tasks) ?? 0)))
            .ToList();
    }

    /// <summary>チャートの表示期間を、選択中プロジェクトの開始日とタスクの終了日から算出する。</summary>
    /// <param name="tasks">選択中プロジェクトの全タスク。</param>
    private void CalculateChartPeriod(List<WbsTask> tasks)
    {
        var projectStartDates = _groups
            .Select(g => g.Project.StartDate)
            .ToList();
        _chartStart = projectStartDates.Count > 0 ? projectStartDates.Min() : DateOnly.FromDateTime(DateTime.Today);

        var endDates = tasks
            .Select(t => t.EndDate)
            .Where(d => d.HasValue)
            .Select(d => d!.Value)
            .ToList();
        var lastEndDate = endDates.Count > 0 ? endDates.Max() : _chartStart;
        _chartEnd = lastEndDate.AddDays(30);
    }

    /// <summary>プロジェクト単位のタスクツリー・空タスクメッセージ行を表示順に列挙した一覧を構築する。担当者フィルターを反映する。</summary>
    /// <returns>表示行の一覧。</returns>
    private List<GanttRowItem> BuildDisplayRows()
    {
        var rows = new List<GanttRowItem>();
        foreach (var group in _groups)
        {
            var projectId = group.Project.Id.ToString();
            rows.Add(new GanttGroupRowItem(projectId, GanttGroupRowKind.ProjectHeader, group.Project.Name));
            if (group.Roots.Count == 0)
            {
                rows.Add(new GanttGroupRowItem(projectId, GanttGroupRowKind.Message, "タスクが登録されていません"));
                continue;
            }

            var keepTaskIds = BuildAssigneeFilterKeepSet(group.Tasks, group.Roots);
            var hasVisibleTask = false;
            foreach (var node in GetVisibleFilteredNodes(group.Roots, keepTaskIds))
            {
                rows.Add(new GanttTaskRowItem(node));
                hasVisibleTask = true;
            }

            if (!hasVisibleTask)
                rows.Add(new GanttGroupRowItem(projectId, GanttGroupRowKind.Message, "該当するタスクがありません"));
        }
        return rows;
    }

    /// <summary>
    /// 担当者フィルターに一致するリーフタスクと、その祖先タスクのIDセットを返す。フィルター未指定の場合は全タスクIDを返す。
    /// </summary>
    /// <param name="tasks">対象プロジェクトの全タスク（祖先を辿るために使用）。</param>
    /// <param name="roots">対象プロジェクトのルートノード群。</param>
    /// <returns>表示を維持するタスクIDのセット。</returns>
    private HashSet<int> BuildAssigneeFilterKeepSet(List<WbsTask> tasks, List<TaskNode> roots)
    {
        if (_filterAssigneeName is null)
            return TaskTreeHelper.GetAllNodesInDisplayOrder(roots).Select(n => n.Task.Id).ToHashSet();

        var taskById = tasks.ToDictionary(t => t.Id);
        var keep = new HashSet<int>();
        foreach (var leaf in TaskTreeHelper.GetAllLeafNodes(roots))
        {
            if (!leaf.Task.AssigneeId.HasValue) continue;
            if (!_assigneeNames.TryGetValue(leaf.Task.AssigneeId.Value, out var name) || name != _filterAssigneeName) continue;

            int? id = leaf.Task.Id;
            while (id.HasValue)
            {
                keep.Add(id.Value);
                id = taskById.TryGetValue(id.Value, out var t) ? t.ParentId : null;
            }
        }
        return keep;
    }

    /// <summary>展開状態とフィルターの両方を考慮して表示対象のノードを列挙する。</summary>
    /// <param name="nodes">対象ノード群。</param>
    /// <param name="keepTaskIds">表示を維持するタスクIDセット。</param>
    private static IEnumerable<TaskNode> GetVisibleFilteredNodes(List<TaskNode> nodes, HashSet<int> keepTaskIds)
    {
        foreach (var node in nodes)
        {
            if (!keepTaskIds.Contains(node.Task.Id)) continue;
            yield return node;
            if (node.IsExpanded && node.HasChildren)
                foreach (var child in GetVisibleFilteredNodes(node.Children, keepTaskIds))
                    yield return child;
        }
    }

    #endregion

    #region 操作

    /// <summary>プロジェクトの選択状態を切り替え、選択内容を保存してから再読み込みする。再描画後に今日の位置へ中央スクロールし直す。</summary>
    /// <param name="projectId">対象プロジェクトID。</param>
    private async Task ToggleProject(int projectId)
    {
        if (!_selectedProjectIds.Remove(projectId))
            _selectedProjectIds.Add(projectId);

        SaveSelectedProjectIds();
        await ReloadAsync();
        _needsRecenter = true;
    }

    /// <summary>チャートのスケールを切り替える。</summary>
    /// <param name="scale">切り替え先のスケール。</param>
    private void SetScale(ChartScale scale)
    {
        _scale = scale;
        if (_selectedProjectIds.Count > 0)
            BuildColumns();
    }

    /// <summary>担当者フィルターを変更する。</summary>
    /// <param name="assigneeName">絞り込む担当者名。<see langword="null"/> の場合は絞り込まない。</param>
    private void OnFilterAssigneeChanged(string? assigneeName) => _filterAssigneeName = assigneeName;

    /// <summary>タスクノードの展開状態を切り替える。</summary>
    /// <param name="node">対象ノード。</param>
    private static void ToggleExpand(TaskNode node) => node.IsExpanded = !node.IsExpanded;

    /// <summary>休日設定モーダルを閉じ、変更後の全体休日で表示を更新する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task HandleHolidayModalClose()
    {
        _isHolidayModalOpen = false;
        await LoadGlobalHolidaysAsync();
        if (_selectedProjectIds.Count > 0)
            BuildColumns();
    }

    /// <summary>担当者設定モーダルを閉じ、変更後の担当者で表示を更新する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task HandleAssigneeModalClose()
    {
        _isAssigneeModalOpen = false;
        await ReloadAsync();
    }

    #endregion

    #region 選択状態の永続化

    /// <summary>前回保存された選択プロジェクトID一覧を読み込む。</summary>
    /// <returns>選択プロジェクトIDの集合。保存がない場合は空集合。</returns>
    private static HashSet<int> LoadSelectedProjectIds()
    {
        var saved = Preferences.Default.Get(SelectedProjectIdsPreferenceKey, string.Empty);
        return saved
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => int.TryParse(s, out var id) ? id : (int?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToHashSet();
    }

    /// <summary>選択プロジェクトID一覧を保存する。選択肢から除外中の完了プロジェクトの選択IDも併せて保存する。</summary>
    private void SaveSelectedProjectIds()
        => Preferences.Default.Set(SelectedProjectIdsPreferenceKey, string.Join(",", _selectedProjectIds.Union(_hiddenSelectedProjectIds)));

    #endregion

    /// <summary>プロジェクト単位のタスクツリーのグループ。</summary>
    /// <param name="Project">対象プロジェクト。</param>
    /// <param name="Tasks">当該プロジェクトの全タスク（祖先を辿るために使用）。</param>
    /// <param name="Roots">当該プロジェクトのタスクツリーのルートノード群。</param>
    private sealed record ProjectGroup(Project Project, List<WbsTask> Tasks, List<TaskNode> Roots);
}
