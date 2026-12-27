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

        var holidays = await GlobalHolidayRepo.GetAllAsync();
        _globalHolidays = holidays
            .Select(h => h.Date)
            .ToHashSet();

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

    /// <summary>選択中プロジェクトのタスクツリー・担当者名・チャート期間を読み込み直す。</summary>
    private async Task ReloadAsync()
    {
        if (_selectedProjectIds.Count == 0)
        {
            _groups = [];
            _assigneeNames = [];
            _barColors = [];
            _assigneeFilterOptions = [];
            _chartColumns = [];
            return;
        }

        var tasks = await TaskRepo.GetByProjectsAsync(_selectedProjectIds);
        var assignees = await AssigneeRepo.GetByProjectsAsync(_selectedProjectIds);
        _assigneeNames = assignees.ToDictionary(a => a.Id, a => a.Name);
        _assigneeFilterOptions = assignees.Select(a => a.Name).Distinct().OrderBy(n => n, StringComparer.Ordinal).ToList();
        var colorByName = AssigneeColorHelper.BuildColors(_assigneeFilterOptions.Select((name, i) => (i, name)))
            .Where(c => c.AssigneeId is not null)
            .ToDictionary(c => c.Name, c => c.Color);
        _barColors = assignees.ToDictionary(a => a.Id, a => colorByName[a.Name]);
        if (_filterAssigneeName is not null && !_assigneeFilterOptions.Contains(_filterAssigneeName))
            _filterAssigneeName = null;

        var tasksByProject = tasks.GroupBy(t => t.ProjectId).ToDictionary(g => g.Key, g => g.ToList());
        _groups = _allProjects
            .Where(p => _selectedProjectIds.Contains(p.Id))
            .Select(p =>
            {
                var projectTasks = tasksByProject.GetValueOrDefault(p.Id, []);
                return new ProjectGroup(p, projectTasks, TaskTreeHelper.BuildTree(projectTasks));
            })
            .ToList();

        CalculateChartPeriod(tasks);
        _chartColumns = GanttChartLayoutHelper.BuildColumns(_scale, _chartStart, _chartEnd, _globalHolidays);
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
        _chartColumns = GanttChartLayoutHelper.BuildColumns(_scale, _chartStart, _chartEnd, _globalHolidays);
    }

    /// <summary>担当者フィルターを変更する。</summary>
    /// <param name="assigneeName">絞り込む担当者名。<see langword="null"/> の場合は絞り込まない。</param>
    private void OnFilterAssigneeChanged(string? assigneeName) => _filterAssigneeName = assigneeName;

    /// <summary>タスクノードの展開状態を切り替える。</summary>
    /// <param name="node">対象ノード。</param>
    private static void ToggleExpand(TaskNode node) => node.IsExpanded = !node.IsExpanded;

    /// <summary>プロジェクト一覧画面に戻る。</summary>
    private void GoBack() => Nav.NavigateTo("/");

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
