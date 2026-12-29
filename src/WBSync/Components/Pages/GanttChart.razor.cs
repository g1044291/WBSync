using Microsoft.AspNetCore.Components;
using WBSync.Components.Gantt;
using WBSync.Helpers;
using WBSync.Enums;
using WBSync.Models;
using WBSync.Services;

namespace WBSync.Components.Pages;

/// <summary>ガントチャート画面のコードビハインド。中央のカードは、ダッシュボード・工数管理・稼働カレンダーにも切り替えられる。</summary>
public partial class GanttChart
{
    /// <summary>表示するプロジェクトID。</summary>
    [Parameter] public int ProjectId { get; set; }

    /// <summary>中央のカードに表示中の内容。</summary>
    private ProjectView _currentView = ProjectView.Gantt;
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
    private Dictionary<int, IReadOnlySet<DateOnly>> _assigneeHolidays = [];
    /// <summary>タスクIDごとの付与タグ名（名前順）。タグのないタスクは含まない。</summary>
    private Dictionary<int, List<string>> _taskTags = [];
    private StatusMessage? _pageStatus;
    /// <summary>プロジェクトのマイルストーン（日付順）。タイムラインに◆マークと縦線で表示する。</summary>
    private List<Milestone> _milestones = [];

    #region 絞り込み

    /// <summary>列見出しのフィルター、または絞り込みの設定モーダルで指定した絞り込み条件。</summary>
    private GanttColumnFilter _filter = new();
    /// <summary>フィルターを開いている列。開いていない場合は <see langword="null"/>。</summary>
    private GanttFilterKind? _openFilterColumn;
    /// <summary>タグの選択肢（名前順、末尾は「タグなし」）。</summary>
    private List<FilterOption<string>> _tagOptions = [];
    /// <summary>担当者の選択肢（名前順、末尾は「未設定」）。</summary>
    private List<FilterOption<int?>> _assigneeOptions = [];

    #endregion

    #region 負荷・警告の表示データ

    /// <summary>担当者の表示色（担当者名順、ダッシュボードと同じ割り当て）。末尾は「担当者なし」。</summary>
    private List<AssigneeColor> _assigneeColors = [];
    /// <summary>担当者IDからバーの色への対応表。</summary>
    private Dictionary<int, string> _barColors = [];
    /// <summary>左メニューに表示するフェーズの進捗。</summary>
    private List<ProgressItem> _phases = [];
    /// <summary>同一担当者の別タスクと稼働日が重複しているタスクのIDと重複日数。</summary>
    private Dictionary<int, int> _overlapDays = [];
    /// <summary>先行タスクの終了日以前に開始するタスクのIDと、その先行タスクの情報。</summary>
    private Dictionary<int, PredecessorConflict> _predecessorConflicts = [];
    private List<GanttAlert> _alerts = [];
    /// <summary>プロジェクト名の下に表示する、要対応の件数の要約。</summary>
    private string _summaryText = string.Empty;
    private List<DailyLoad> _dailyLoads = [];
    private List<AssigneeLoad> _assigneeLoads = [];
    private string _loadPeriodLabel = string.Empty;

    #endregion

    #region バーのドラッグ状態

    /// <summary>ドラッグ中のバーに表示する吹き出し。ドラッグ中でない場合は <see langword="null"/>。</summary>
    private GanttBarDragTip? _dragTip;
    /// <summary>ドラッグ中に仮の日付へ書き換えたタスクの、元の開始日・終了日。</summary>
    private readonly Dictionary<int, (DateOnly? Start, DateOnly? End)> _dragOriginalDates = [];
    /// <summary>ドロップ後の保存中か。保存が終わるまで次のドラッグを受け付けない。</summary>
    private bool _disableBarDrag;

    #endregion

    #region モーダル状態

    /// <summary>絞り込みの設定モーダルを表示中か。</summary>
    private bool _isFilterModalOpen;
    /// <summary>担当者設定モーダルを表示中か。</summary>
    private bool _isAssigneeModalOpen;
    /// <summary>担当者・個人休日を変更した回数。ダッシュボード・工数管理・稼働カレンダーの <c>@key</c> に使い、変更後に作り直して最新のデータを読み込ませる。</summary>
    private int _assigneeVersion;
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

    /// <summary>ガントチャート本体。</summary>
    private GanttView? _ganttView;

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
        await LoadAssigneesAsync();
        SetTasks(tasks);
        await LoadTagsAsync();

        var holidays = await GlobalHolidayRepo.GetAllAsync();
        _globalHolidays = holidays
            .Select(h => h.Date)
            .ToHashSet();

        _milestones = await MilestoneRepo.GetByProjectAsync(ProjectId);

        RebuildChart();
    }

    #endregion

    #region Scale management

    /// <summary>チャートのスケールを切り替える。</summary>
    /// <param name="scale">切り替え先のスケール。</param>
    private void SetScale(ChartScale scale)
    {
        _scale = scale;
        BuildColumns();
    }

    /// <summary>「今日」ボタンが押されたときに、今日の列がタイムラインの中央に来るよう横スクロールする。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private Task ScrollToTodayAsync() => _ganttView?.CenterTodayAsync() ?? Task.CompletedTask;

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

    /// <summary>チャートの表示期間・列と、負荷・警告の表示データを作り直す。</summary>
    private void RebuildChart()
    {
        CalculateChartPeriod();
        BuildColumns();
    }

    /// <summary>現在のスケールと表示期間でチャートの列を作り直し、負荷・警告の表示データも列に合わせて更新する。</summary>
    private void BuildColumns()
    {
        _chartColumns = GanttChartLayoutHelper.BuildColumns(_scale, _chartStart, _chartEnd, _globalHolidays);
        UpdateInsights();
    }

    #endregion

    #region 負荷・警告

    /// <summary>
    /// 現在のタスクの日付から、予定の重複・先行タスクとの前後関係・要対応・日ごとの負荷・担当者の負荷・フェーズの進捗を計算し直す。
    /// バーのドラッグ中にも呼ぶため、DB には触れない。
    /// </summary>
    private void UpdateInsights()
    {
        var leafTasks = TaskSummaryHelper.GetLeafTasks(_taskRoots);
        var allocations = WorkloadHelper.BuildAllocations(leafTasks, _globalHolidays, _assigneeHolidays);
        var counts = WorkloadHelper.CountByDay(allocations);

        _overlapDays = WorkloadHelper.BuildOverlapDays(allocations, counts);
        _predecessorConflicts = PredecessorConflictHelper.BuildConflicts(_taskRoots);
        _alerts = WorkloadHelper.BuildAlerts(leafTasks, allocations, counts, _assigneeColors, _assigneeNames, _today);
        _summaryText = WorkloadHelper.BuildSummaryText(leafTasks, _alerts.Count, _today);
        _dailyLoads = _scale == ChartScale.Day
            ? WorkloadHelper.BuildDailyLoads(_chartColumns, counts, _assigneeColors)
            : [];

        var window = WorkloadHelper.BuildLoadWindow(_today, _globalHolidays);
        _assigneeLoads = WorkloadHelper.BuildAssigneeLoads(window, counts, _assigneeColors, _assigneeHolidays);
        _loadPeriodLabel = WorkloadHelper.FormatLoadPeriod(window);

        _phases = _taskRoots
            .Where(r => r.HasChildren)
            .Select(r => new ProgressItem(
                r.Task.Name,
                (int)Math.Round(TaskSummaryHelper.CalcProgress(TaskSummaryHelper.GetLeafTasks(r.Children)) ?? 0)))
            .ToList();
    }

    #endregion

    #region 担当者

    /// <summary>担当者と個人休日を読み込み、担当者名・表示色・個人休日の対応表を作り直す。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task LoadAssigneesAsync()
    {
        var assignees = await AssigneeRepo.GetByProjectAsync(ProjectId);
        var holidays = new Dictionary<int, IReadOnlySet<DateOnly>>();
        foreach (var assignee in assignees)
            holidays[assignee.Id] = (await AssigneeHolidayRepo.GetEffectiveDatesByAssigneeAsync(assignee.Id)).ToHashSet();

        _allAssignees = assignees;
        _assigneeHolidays = holidays;
        _assigneeNames = assignees.ToDictionary(a => a.Id, a => a.Name);
        _assigneeColors = AssigneeColorHelper.BuildColors(
            assignees.OrderBy(a => a.Name, StringComparer.Ordinal).Select(a => (a.Id, a.Name)));
        _barColors = _assigneeColors
            .Where(c => c.AssigneeId is not null)
            .ToDictionary(c => c.AssigneeId!.Value, c => c.Color);
        _assigneeOptions = assignees
            .OrderBy(a => a.Name, StringComparer.Ordinal)
            .Select(a => new FilterOption<int?>(a.Id, a.Name))
            .Append(new FilterOption<int?>(null, "（未設定）"))
            .ToList();
    }

    /// <summary>
    /// 担当者設定モーダルで担当者・個人休日が変更されたとき、読み込み直して表示に反映する。
    /// ガントチャート以外を表示中の場合は、その表示も作り直す。タスクのスケジュールは再計算しない。
    /// </summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task HandleAssigneesChanged()
    {
        await LoadAssigneesAsync();
        NormalizeFilter();
        UpdateInsights();
        _assigneeVersion++;
    }

    #endregion

    #region タグ

    /// <summary>プロジェクトのタグ一覧とタスクごとの付与タグを読み込む。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task LoadTagsAsync()
    {
        _tagOptions = (await TagRepo.GetByProjectAsync(ProjectId))
            .Select(t => new FilterOption<string>(t.Name, t.Name))
            .Append(new FilterOption<string>(GanttColumnFilter.NoTag, "（タグなし）"))
            .ToList();
        _taskTags = await TagRepo.GetTagNamesByTaskAsync(ProjectId);
    }

    #endregion

    #region 絞り込み条件

    /// <summary>絞り込みの設定モーダルを開く。列見出しのフィルターを開いている場合は閉じる。</summary>
    private void OpenFilterModal()
    {
        _openFilterColumn = null;
        _isFilterModalOpen = true;
    }

    /// <summary>タスク・タグ・担当者の変更後に、存在しなくなった選択肢を絞り込み条件から取り除く。</summary>
    private void NormalizeFilter()
        => _filter = GanttFilterHelper.Normalize(
            _filter, _taskRoots, _tagOptions.ConvertAll(o => o.Value), _assigneeOptions.ConvertAll(o => o.Value));

    /// <summary>絞り込み中の条件の種類と内容を返す。</summary>
    /// <returns>絞り込み中の条件（表示順）。</returns>
    private List<FilterOption<GanttFilterKind>> BuildFilterConditions()
        => GanttFilterKindExtensions.All
            .Where(_filter.IsActive)
            .Select(kind => new FilterOption<GanttFilterKind>(
                kind, GanttFilterHelper.Describe(_filter, kind, _taskRoots, _tagOptions, _assigneeOptions)))
            .ToList();

    /// <summary>絞り込み中の列を返す。タグの絞り込みはタスク名列に含める。</summary>
    /// <returns>絞り込み中の列のセット。</returns>
    private HashSet<GanttFilterKind> GetFilteredColumns()
        => GanttFilterKindExtensions.All
            .Where(_filter.IsActive)
            .Select(kind => kind == GanttFilterKind.Tag ? GanttFilterKind.TaskName : kind)
            .ToHashSet();

    /// <summary>
    /// 絞り込みの判定に使うタスクの日付を返す。バーのドラッグ中は、ドラッグ中の行が消えないよう元の日付で判定する。
    /// </summary>
    /// <param name="task">対象タスク。</param>
    /// <returns>開始日と終了日。</returns>
    private (DateOnly? Start, DateOnly? End) GetFilterDates(WbsTask task)
        => _dragOriginalDates.TryGetValue(task.Id, out var dates) ? dates : (task.StartDate, task.EndDate);

    #endregion

    #region 表示行

    /// <summary>
    /// ガントチャートに表示する行の一覧を構築する。展開状態と列のフィルターを反映し、
    /// 表示するタスクがない場合はメッセージ行を1行返す。
    /// </summary>
    /// <returns>表示行の一覧。</returns>
    private List<GanttRowItem> BuildRows()
    {
        var keepSet = GanttFilterHelper.BuildKeepSet(_filter, _taskRoots, _taskTags, _assigneeNames, GetFilterDates);
        var rows = TaskTreeHelper.GetVisibleNodes(_taskRoots, keepSet)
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
    /// 絞り込みで一部の兄弟が非表示の場合、非表示の兄弟は元の位置に固定し、表示中の兄弟だけを並べ替える。
    /// </summary>
    /// <param name="taskIds">画面上に表示されている兄弟タスクIDの新しい順序。</param>
    /// <returns>非同期処理のタスク。</returns>
    private async Task OnSortOrderChanged(int[] taskIds)
    {
        var orderedIds = MergeSiblingOrder(taskIds);

        // ドロップした行は JS が元の位置へ戻しているため、保存を待たずに新しい順序で描画する
        foreach (var task in _allTasks)
        {
            var index = orderedIds.IndexOf(task.Id);
            if (index >= 0) task.SortOrder = index;
        }
        SetTasks([.. _allTasks.OrderBy(t => t.SortOrder)]);
        StateHasChanged();

        for (var i = 0; i < orderedIds.Count; i++)
            await TaskRepo.UpdateSortOrderAsync(orderedIds[i], i);

        SetTasks(await TaskRepo.GetByProjectAsync(ProjectId));
        UpdateInsights();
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

    #region バーのドラッグ

    /// <summary>ドラッグ操作に応じた、変更後の開始日・終了日を計算する。</summary>
    /// <param name="task">対象タスク（変更前の日付を持つこと）。</param>
    /// <param name="args">移動日数と、終了日だけの変更かどうか。</param>
    /// <returns>変更後の開始日と終了日。日付が未設定・逆転している場合は <see langword="null"/>。</returns>
    private (DateOnly Start, DateOnly End)? CalcDraggedDates(WbsTask task, GanttBarDragArgs args)
        => args.ResizesEnd
            ? ScheduleShiftHelper.CalcResizedDates(task, args.DeltaDays, _globalHolidays, _assigneeHolidays)
            : ScheduleShiftHelper.CalcMovedDates(task, args.DeltaDays, _chartStart, _globalHolidays, _assigneeHolidays);

    /// <summary>
    /// バーのドラッグ中に呼ばれ、変更後の日付と後続タスクへの影響を仮に反映して表示を更新する。DB には保存しない。
    /// </summary>
    /// <param name="args">対象タスク・移動日数・終了日だけの変更かどうか。</param>
    private void HandleBarDragging(GanttBarDragArgs args)
    {
        if (_disableBarDrag) return;
        RestoreDragOriginalDates();
        _dragTip = null;

        var task = _allTasks.FirstOrDefault(t => t.Id == args.TaskId);
        if (task is not null
            && CalcDraggedDates(task, args) is { } moved)
        {
            // 後続タスクは、保存時（ScheduleService）と同じく終了日が変わる場合だけ動かす
            var successors = moved.End == task.EndDate
                ? []
                : ScheduleShiftHelper.CalcSuccessorDates(_allTasks, task.Id, moved.End, _globalHolidays, _assigneeHolidays);
            ApplyDragDates(task, moved.Start, moved.End);
            foreach (var successor in _allTasks)
                if (successors.TryGetValue(successor.Id, out var dates))
                    ApplyDragDates(successor, dates.Start, dates.End);

            UpdateInsights();
            _dragTip = BuildDragTip(task, moved.Start, moved.End, successors.Count);
            return;
        }
        UpdateInsights();
    }

    /// <summary>バーがドロップされたときに、変更後の日付を保存して後続タスクへ伝播する。</summary>
    /// <param name="args">対象タスク・移動日数・終了日だけの変更かどうか。</param>
    /// <returns>非同期処理のタスク。</returns>
    private async Task HandleBarDropped(GanttBarDragArgs args)
    {
        if (_disableBarDrag) return;
        RestoreDragOriginalDates();
        _dragTip = null;

        var task = _allTasks.FirstOrDefault(t => t.Id == args.TaskId);
        if (task is null
            || CalcDraggedDates(task, args) is not { } moved
            || (moved.Start == task.StartDate && moved.End == task.EndDate))
        {
            UpdateInsights();
            return;
        }

        _disableBarDrag = true;
        _pageStatus = null;
        try
        {
            var oldEndDate = task.EndDate;
            task.StartDate = moved.Start;
            task.EndDate = moved.End;
            await TaskRepo.UpdateAsync(task);
            await ScheduleService.PropagateSuccessorsAsync(ProjectId, task, oldEndDate);
        }
        catch (Exception ex)
        {
            _pageStatus = StatusMessage.Error($"日程の変更に失敗しました: {ex.InnerException?.Message ?? ex.Message}");
        }
        finally
        {
            // 失敗した場合も、画面を DB の状態に合わせる
            await ReloadTasksAsync();
            _disableBarDrag = false;
        }
    }

    /// <summary>バーのドラッグが取り消されたときに、元の日付へ戻す。</summary>
    private void HandleBarDragCanceled()
    {
        RestoreDragOriginalDates();
        _dragTip = null;
        UpdateInsights();
    }

    /// <summary>元の日付を控えたうえで、タスクの日付をドラッグ中の仮の日付に書き換える。</summary>
    /// <param name="task">対象タスク。</param>
    /// <param name="start">仮の開始日。</param>
    /// <param name="end">仮の終了日。</param>
    private void ApplyDragDates(WbsTask task, DateOnly? start, DateOnly? end)
    {
        _dragOriginalDates[task.Id] = (task.StartDate, task.EndDate);
        task.StartDate = start;
        task.EndDate = end;
    }

    /// <summary>ドラッグ中の仮の日付を、控えておいた元の日付に戻す。</summary>
    private void RestoreDragOriginalDates()
    {
        foreach (var task in _allTasks)
            if (_dragOriginalDates.TryGetValue(task.Id, out var dates))
                (task.StartDate, task.EndDate) = dates;
        _dragOriginalDates.Clear();
    }

    /// <summary>ドラッグ中の吹き出しの内容を作成する。</summary>
    /// <param name="task">ドラッグ中のタスク。</param>
    /// <param name="start">移動後の開始日。</param>
    /// <param name="end">移動後の終了日。</param>
    /// <param name="successorCount">一緒に動く後続タスクの件数。</param>
    /// <returns>吹き出しの内容。</returns>
    private GanttBarDragTip BuildDragTip(WbsTask task, DateOnly start, DateOnly end, int successorCount)
    {
        var notes = new List<string>();
        if (_overlapDays.TryGetValue(task.Id, out var days))
        {
            var name = task.AssigneeId is { } id ? _assigneeNames.GetValueOrDefault(id, "担当者") : "担当者";
            notes.Add($"{name}の予定が{days}日重複します");
        }
        if (successorCount > 0) notes.Add($"後続タスク{successorCount}件も移動します");
        return new GanttBarDragTip(task.Id, $"{start:M/d}〜{end:M/d}", notes);
    }

    #endregion

    #region ナビゲーション・操作

    /// <summary>
    /// マイルストーンが追加・編集・削除されたとき、表示中のマイルストーンを差し替え、チャートの表示期間と列を作り直す。
    /// タスクのスケジュールは再計算しない。
    /// </summary>
    /// <param name="milestones">最新のマイルストーン一覧（日付順）。</param>
    private void HandleMilestonesChanged(List<Milestone> milestones)
    {
        _milestones = milestones;
        RebuildChart();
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

    /// <summary>
    /// タスク一覧・チャート列を再読み込みする。
    /// 工数管理でタスクが変更されたときにも呼び、ガントチャート・左メニューの進捗・見出しの要約に反映する。
    /// </summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task ReloadTasksAsync()
    {
        SetTasks(await TaskRepo.GetByProjectAsync(ProjectId));
        await LoadTagsAsync();
        NormalizeFilter();
        RebuildChart();
    }

    /// <summary>表示するタスクを差し替え、ツリーを作り直す。折りたたんでいた親タスクは折りたたんだままにする。</summary>
    /// <param name="tasks">プロジェクト内の全タスク。</param>
    private void SetTasks(List<WbsTask> tasks)
    {
        var collapsedIds = TaskTreeHelper.GetAllNodesInDisplayOrder(_taskRoots)
            .Where(n => !n.IsExpanded)
            .Select(n => n.Task.Id)
            .ToHashSet();

        _allTasks = tasks;
        _taskRoots = TaskTreeHelper.BuildTree(tasks);
        var nodes = TaskTreeHelper.GetAllNodesInDisplayOrder(_taskRoots).ToList();
        foreach (var node in nodes.Where(n => collapsedIds.Contains(n.Task.Id)))
            node.IsExpanded = false;
        _allTasksWbsOrdered = nodes.Select(n => n.Task).ToList();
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
