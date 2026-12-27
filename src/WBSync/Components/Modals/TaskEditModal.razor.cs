using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using WBSync.Enums;
using WBSync.Helpers;
using WBSync.Models;

namespace WBSync.Components.Modals;

/// <summary>タスク編集モーダルのコードビハインド。新規作成と既存タスク編集を兼ねる。</summary>
public partial class TaskEditModal
{
    /// <summary>モーダルの開閉状態。</summary>
    [Parameter] public bool IsOpen { get; set; }

    /// <summary>編集対象のタスク。<see langword="null"/> の場合は新規作成モード。</summary>
    [Parameter] public WbsTask? Task { get; set; }

    /// <summary>タスクを作成・編集するプロジェクトID。</summary>
    [Parameter] public int ProjectId { get; set; }

    /// <summary>新規作成時のデフォルト親タスクID。</summary>
    [Parameter] public int? ParentId { get; set; }

    /// <summary>担当者の選択肢一覧。</summary>
    [Parameter, EditorRequired] public List<Assignee> Assignees { get; set; } = [];

    /// <summary>親タスク・先行タスクの候補に使用する全タスク一覧。</summary>
    [Parameter, EditorRequired] public List<WbsTask> AllTasks { get; set; } = [];

    /// <summary>モーダルを閉じるときに呼び出されるコールバック。</summary>
    [Parameter] public EventCallback OnClose { get; set; }

    /// <summary>タスク保存完了時に呼び出されるコールバック。保存されたタスクを渡す。</summary>
    [Parameter] public EventCallback<WbsTask> OnSaved { get; set; }

    /// <summary>タスク削除完了時に呼び出されるコールバック。削除されたタスクIDを渡す。</summary>
    [Parameter] public EventCallback<int> OnDeleted { get; set; }

    private string _title => Task is null ? "タスクを追加" : "タスクを編集";
    private string _deleteMessage => $"「{Task?.Name}」およびその配下のタスクをすべて削除します。この操作は元に戻せません。";

    /// <summary>編集中のタスクが子タスクを持つ親タスクかどうか。</summary>
    private bool _isParent => Task is not null && AllTasks.Any(t => t.ParentId == Task.Id);

    /// <summary>「終了日を計算」ボタンの活性条件。開始日・予定工数の両方が入力されている場合のみ活性化する。</summary>
    private bool _canCalcEndDate => _startDate.HasValue && ParsePlannedWorkDays().HasValue;

    /// <summary>「先行タスクから開始日を設定」ボタンの活性条件。先行タスクが選択され、その終了日が設定済みの場合のみ活性化する。</summary>
    private bool _canSetStartDateFromPredecessor => _predecessor?.EndDate is not null;

    // フォーム状態
    private string _name = string.Empty;
    private WbsTask? _parent;
    private Assignee? _assignee;
    private string _workDaysStr = string.Empty;
    private string _plannedWorkDaysStr = string.Empty;
    private DateOnly? _startDate;
    private DateOnly? _endDate;
    private WbsTask? _predecessor;
    private WbsTaskStatus _status = WbsTaskStatus.NotStarted;
    private int _progress;

    /// <summary>進捗率の入力欄に表示中の値（確定前の入力途中を含む）。残作業工数の表示だけに使う。空欄・範囲外の場合は <see langword="null"/>。</summary>
    private int? _progressInput;

    private string _notes = string.Empty;
    private List<string> _selectedTags = [];
    private string _tagInput = string.Empty;
    private List<string> _projectTags = [];

    /// <summary>タグ入力欄の候補。プロジェクト内の既存タグのうち、未付与のもの。</summary>
    private IEnumerable<string> _tagCandidates => _projectTags.Where(t => !_selectedTags.Contains(t));

    private List<WbsTask> _parentCandidates = [];
    private List<WbsTask> _predecessorCandidates = [];
    private Dictionary<int, int> _taskLevels = [];
    private bool _isDirty;
    private bool _disableSave;
    private StatusMessage? _formStatus;
    private bool _showUnsavedDialog;
    private bool _showDeleteDialog;

    // パラメーター変化の追跡
    private bool _lastIsOpen;
    private int? _lastTaskId;

    /// <inheritdoc/>
    protected override async Task OnParametersSetAsync()
    {
        var shouldReset = (IsOpen && !_lastIsOpen) ||
                          (IsOpen && Task?.Id != _lastTaskId);
        _lastIsOpen = IsOpen;
        _lastTaskId = Task?.Id;

        if (!shouldReset) return;

        _isDirty = false;
        _formStatus = null;
        _showUnsavedDialog = false;
        _showDeleteDialog = false;

        BuildTaskLevels();
        _parentCandidates = BuildParentCandidates();
        _predecessorCandidates = BuildPredecessorCandidates();

        if (Task is null)
        {
            _name = string.Empty;
            _parent = _parentCandidates.FirstOrDefault(t => t.Id == ParentId);
            _assignee = null;
            _workDaysStr = string.Empty;
            _plannedWorkDaysStr = string.Empty;
            _startDate = null;
            _endDate = null;
            _predecessor = null;
            _status = WbsTaskStatus.NotStarted;
            _progress = 0;
            _notes = string.Empty;
        }
        else
        {
            _name = Task.Name;
            _parent = _parentCandidates.FirstOrDefault(t => t.Id == Task.ParentId);
            _assignee = Assignees.FirstOrDefault(a => a.Id == Task.AssigneeId);
            _workDaysStr = Task.WorkDays?.ToString() ?? string.Empty;
            _plannedWorkDaysStr = Task.PlannedWorkDays.HasValue ? FormatPlannedWorkDays(Task.PlannedWorkDays.Value) : string.Empty;
            _startDate = Task.StartDate;
            _endDate = Task.EndDate;
            _predecessor = _predecessorCandidates.FirstOrDefault(t => t.Id == Task.PredecessorId);
            _status = Task.Status;
            _progress = Task.Progress;
            _notes = Task.Notes ?? string.Empty;
        }
        _progressInput = _progress;

        await LoadTagsAsync();
    }

    /// <summary>プロジェクト内の既存タグと、編集対象タスクに付与済みのタグを読み込む。</summary>
    private async Task LoadTagsAsync()
    {
        _tagInput = string.Empty;
        _selectedTags = [];
        _projectTags = [];

        try
        {
            var taskId = Task?.Id;
            _projectTags = (await TagRepo.GetByProjectAsync(ProjectId)).Select(t => t.Name).ToList();
            if (taskId.HasValue)
            {
                var tagsByTask = await TagRepo.GetTagNamesByTaskAsync(ProjectId);
                // 読み込み中に別タスクへ切り替わった場合は反映しない
                if (Task?.Id == taskId && tagsByTask.TryGetValue(taskId.Value, out var names))
                    _selectedTags = names;
            }
        }
        catch (Exception ex)
        {
            _formStatus = StatusMessage.Error($"タグの読み込みに失敗しました: {ex.Message}");
        }
    }

    /// <summary>全タスクの階層レベル（0 始まり）を計算して <see cref="_taskLevels"/> に格納する。</summary>
    private void BuildTaskLevels()
    {
        _taskLevels = [];
        foreach (var task in AllTasks)
        {
            var level = 0;
            var parentId = task.ParentId;
            while (parentId.HasValue)
            {
                level++;
                var parent = AllTasks.FirstOrDefault(t => t.Id == parentId.Value);
                if (parent is null) break;
                parentId = parent.ParentId;
            }
            _taskLevels[task.Id] = level;
        }
    }

    /// <summary>タスクIDに対応する表示名（インデント付き）を返す。</summary>
    /// <param name="task">対象タスク。</param>
    internal string GetDisplayName(WbsTask task)
    {
        var indent = _taskLevels.GetValueOrDefault(task.Id);
        return indent == 0 ? task.Name : new string('　', indent) + task.Name;
    }

    /// <summary>親タスク選択肢を構築する。自タスクとその子孫を除外する。</summary>
    private List<WbsTask> BuildParentCandidates()
    {
        if (Task is null) return [.. AllTasks];
        var excludeIds = GetDescendantIds(Task.Id);
        excludeIds.Add(Task.Id);
        return AllTasks.Where(t => !excludeIds.Contains(t.Id)).ToList();
    }

    /// <summary>先行タスク選択肢を構築する。自タスク・子孫・循環依存となるタスクを除外する。</summary>
    private List<WbsTask> BuildPredecessorCandidates()
    {
        if (Task is null) return [.. AllTasks];
        var excludeIds = GetDescendantIds(Task.Id);
        excludeIds.Add(Task.Id);
        foreach (var id in GetSuccessorIds(Task.Id))
            excludeIds.Add(id);
        return AllTasks.Where(t => !excludeIds.Contains(t.Id)).ToList();
    }

    /// <summary>指定タスクの子孫タスクID をすべて返す。</summary>
    /// <param name="taskId">起点タスクID。</param>
    private HashSet<int> GetDescendantIds(int taskId)
    {
        var result = new HashSet<int>();
        foreach (var child in AllTasks.Where(t => t.ParentId == taskId))
        {
            result.Add(child.Id);
            foreach (var id in GetDescendantIds(child.Id))
                result.Add(id);
        }
        return result;
    }

    /// <summary>指定タスクが先行となる後続タスクID をすべて返す（循環依存検出用）。</summary>
    /// <param name="taskId">起点タスクID。</param>
    private HashSet<int> GetSuccessorIds(int taskId)
    {
        var result = new HashSet<int>();
        var queue = new Queue<int>();
        queue.Enqueue(taskId);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var t in AllTasks.Where(t => t.PredecessorId == current))
            {
                if (result.Add(t.Id))
                    queue.Enqueue(t.Id);
            }
        }
        return result;
    }

    /// <summary>
    /// 開始日変更時に予定工数が設定されていれば終了日を再計算する。
    /// </summary>
    /// <param name="d">新しい開始日。</param>
    private async Task HandleStartDateChanged(DateOnly? d)
    {
        _startDate = d;
        _isDirty = true;

        var plannedWorkDays = ParsePlannedWorkDays();
        if (_startDate.HasValue && plannedWorkDays.HasValue)
            _endDate = await ScheduleService.CalcEndDateAsync(_startDate.Value, plannedWorkDays.Value, _assignee?.Id);
    }

    /// <summary>
    /// 担当者変更時に生産性係数が変わるため予定工数を再計算し、終了日も更新する。
    /// </summary>
    /// <param name="assignee">選択された担当者。<see langword="null"/> の場合は担当者なし。</param>
    private async Task HandleAssigneeChanged(Assignee? assignee)
    {
        _assignee = assignee;
        _isDirty = true;

        var workDays = ParseWorkDays();
        if (workDays.HasValue)
            _plannedWorkDaysStr = CalcPlannedWorkDaysStr(workDays.Value);

        var plannedWorkDays = ParsePlannedWorkDays();
        if (_startDate.HasValue && plannedWorkDays.HasValue)
            _endDate = await ScheduleService.CalcEndDateAsync(_startDate.Value, plannedWorkDays.Value, _assignee?.Id);
    }

    /// <summary>
    /// 見積工数変更時に予定工数を自動計算し、開始日が設定されていれば終了日を再計算する。
    /// </summary>
    /// <remarks>
    /// モーダル上で選択中のステータスが「進行中」の場合は、予定工数・期間が計画として確定済みのため
    /// 予定工数・終了日の自動再計算を行わない。
    /// </remarks>
    /// <param name="e">変更イベント。</param>
    private async Task HandleWorkDaysChanged(ChangeEventArgs e)
    {
        _workDaysStr = e.Value?.ToString() ?? string.Empty;
        _isDirty = true;

        if (_status == WbsTaskStatus.InProgress) return;

        var workDays = ParseWorkDays();
        if (workDays.HasValue)
        {
            _plannedWorkDaysStr = CalcPlannedWorkDaysStr(workDays.Value);
        }
        else
        {
            _plannedWorkDaysStr = string.Empty;
        }

        var plannedWorkDays = ParsePlannedWorkDays();
        if (_startDate.HasValue && plannedWorkDays.HasValue)
            _endDate = await ScheduleService.CalcEndDateAsync(_startDate.Value, plannedWorkDays.Value, _assignee?.Id);
    }

    /// <summary>
    /// 予定工数変更時に開始日が設定されていれば終了日を再計算する。
    /// </summary>
    /// <param name="e">変更イベント。</param>
    private async Task HandlePlannedWorkDaysChanged(ChangeEventArgs e)
    {
        _plannedWorkDaysStr = e.Value?.ToString() ?? string.Empty;
        _isDirty = true;

        var plannedWorkDays = ParsePlannedWorkDays();
        if (_startDate.HasValue && plannedWorkDays.HasValue)
            _endDate = await ScheduleService.CalcEndDateAsync(_startDate.Value, plannedWorkDays.Value, _assignee?.Id);
    }

    /// <summary>
    /// 先行タスク選択変更時に開始日・終了日を自動計算する。
    /// 先行タスクの EndDate が未設定の場合は自動計算をスキップする。
    /// </summary>
    /// <param name="predecessor">選択された先行タスク。<see langword="null"/> の場合は先行タスクなし。</param>
    private async Task HandlePredecessorChanged(WbsTask? predecessor)
    {
        _predecessor = predecessor;
        _isDirty = true;

        if (predecessor?.EndDate is not { } predecessorEndDate) return;

        var (startDate, endDate) = await ScheduleService.CalcDatesFromPredecessorAsync(
            predecessorEndDate, ParsePlannedWorkDays(), _assignee?.Id);

        _startDate = startDate;
        _endDate = endDate;
    }

    /// <summary>
    /// 入力中の開始日が、選択中の先行タスクの終了日以前かどうかを判定する。保存は妨げず、警告の表示にだけ使う。
    /// 親タスクの日付は、ガントチャートの表示と同じく子タスクから計算した値を使う。
    /// </summary>
    /// <returns>先行タスクの情報。該当しない場合は <see langword="null"/>。</returns>
    private PredecessorConflict? FindPredecessorConflict()
    {
        if (_predecessor is null) return null;

        var nodes = TaskTreeHelper.GetAllNodesInDisplayOrder(TaskTreeHelper.BuildTree(AllTasks)).ToList();
        var start = _isParent ? nodes.FirstOrDefault(n => n.Task.Id == Task!.Id)?.DisplayStartDate : _startDate;
        return PredecessorConflictHelper.Find(start, nodes.FirstOrDefault(n => n.Task.Id == _predecessor.Id));
    }

    /// <summary>
    /// 「終了日を計算」ボタン押下時に、開始日と予定工数（稼働日カウント）から終了日を計算して自動入力する。
    /// 後続タスクへの伝播は行わない。
    /// </summary>
    private async Task HandleCalcEndDateClick()
    {
        var plannedWorkDays = ParsePlannedWorkDays();
        if (!_startDate.HasValue || !plannedWorkDays.HasValue) return;

        _endDate = await ScheduleService.CalcEndDateAsync(_startDate.Value, plannedWorkDays.Value, _assignee?.Id);
        _isDirty = true;
    }

    /// <summary>
    /// 「先行タスクから開始日を設定」ボタン押下時に、先行タスクの終了日の翌稼働日を開始日に自動入力する。
    /// 終了日は変更せず、後続タスクへの伝播も行わない。
    /// </summary>
    private async Task HandleSetStartDateFromPredecessorClick()
    {
        if (_predecessor?.EndDate is not { } predecessorEndDate) return;

        var (startDate, _) = await ScheduleService.CalcDatesFromPredecessorAsync(predecessorEndDate, null, _assignee?.Id);
        _startDate = startDate;
        _isDirty = true;
    }

    /// <summary>見積工数入力フィールドの文字列を数値にパースする。</summary>
    /// <returns>パース成功時は工数値、入力なし・パース失敗時は <see langword="null"/>。</returns>
    private double? ParseWorkDays()
    {
        if (string.IsNullOrWhiteSpace(_workDaysStr)) return null;
        return double.TryParse(_workDaysStr,
            System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture,
            out var wd) ? wd : null;
    }

    /// <summary>見積工数と選択中担当者の生産性係数から予定工数を算出し、入力欄用の文字列にする。</summary>
    /// <param name="workDays">見積工数（人日）。</param>
    /// <returns>見積工数 ÷ 生産性係数 を小数第4位で丸めた文字列。係数が 0 以下の場合は見積工数をそのまま使う。</returns>
    private string CalcPlannedWorkDaysStr(double workDays)
    {
        var coeff = _assignee?.ProductivityCoefficient ?? 1.0m;
        var planned = coeff > 0 ? workDays / (double)coeff : workDays;
        return FormatPlannedWorkDays(planned);
    }

    /// <summary>予定工数を入力欄用の文字列にフォーマットする。</summary>
    /// <param name="plannedWorkDays">予定工数（人日）。</param>
    /// <returns>小数第4位で丸め、末尾の 0 を省いた文字列（例: 0.25、0.6667）。</returns>
    private static string FormatPlannedWorkDays(double plannedWorkDays)
        => Math.Round(plannedWorkDays, 4).ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>予定工数入力フィールドの文字列を数値にパースする。</summary>
    /// <returns>パース成功時は予定工数値、入力なし・パース失敗時は <see langword="null"/>。</returns>
    private double? ParsePlannedWorkDays()
    {
        if (string.IsNullOrWhiteSpace(_plannedWorkDaysStr)) return null;
        return double.TryParse(_plannedWorkDaysStr,
            System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture,
            out var wd) ? wd : null;
    }

    /// <summary>進捗率の入力中に、残作業工数の表示へ入力途中の値を反映する。</summary>
    /// <remarks>入力途中の値でステータスが切り替わらないよう、進捗率の確定は <see cref="HandleProgressChanged"/> で行う。</remarks>
    /// <param name="e">入力イベント。</param>
    private void HandleProgressInput(ChangeEventArgs e)
        => _progressInput = int.TryParse(e.Value?.ToString(), out var progress) && progress is >= 0 and <= 100
            ? progress
            : null;

    /// <summary>入力中の予定工数・進捗率・ステータスから残作業工数を算出し、表示用にフォーマットする。</summary>
    /// <returns>単位付きの残作業工数。算出できない場合は "-"。子タスクを持つ親タスクは子孫リーフタスクの合計。</returns>
    private string FormatRemainingEffort()
    {
        double? remainingEffort;
        if (_isParent)
        {
            var descendantIds = GetDescendantIds(Task!.Id);
            var parentIds = AllTasks.Where(t => t.ParentId.HasValue).Select(t => t.ParentId!.Value).ToHashSet();
            remainingEffort = RemainingEffortHelper.Sum(AllTasks
                .Where(t => descendantIds.Contains(t.Id) && !parentIds.Contains(t.Id))
                .Select(RemainingEffortHelper.Calc));
        }
        else
        {
            remainingEffort = _progressInput is { } progress
                ? RemainingEffortHelper.Calc(ParsePlannedWorkDays(), progress, _status)
                : null;
        }

        return remainingEffort.HasValue ? $"{PersonDayHelper.FormatWorkDays(remainingEffort)}人日" : "-";
    }

    /// <summary>進捗率変更時にフォームを更新する。100 に変更した場合はステータスを「完了」に切り替える。</summary>
    /// <remarks>100 未満に変更した場合、ステータスは変更しない。</remarks>
    /// <param name="e">変更イベント。</param>
    private void HandleProgressChanged(ChangeEventArgs e)
    {
        _isDirty = true;
        if (!int.TryParse(e.Value?.ToString(), out var progress)) return;

        _progress = progress;
        if (_progress == 100)
            _status = WbsTaskStatus.Completed;
    }

    /// <summary>ステータス選択変更時にフォームを更新する。「完了」に変更した場合は進捗率を 100 に切り替える。</summary>
    /// <remarks>「完了」以外に変更した場合、進捗率は変更しない。</remarks>
    /// <param name="e">変更イベント。</param>
    private void OnStatusChange(ChangeEventArgs e)
    {
        _status = Enum.TryParse<WbsTaskStatus>(e.Value?.ToString(), out var status) ? status : WbsTaskStatus.NotStarted;
        if (_status == WbsTaskStatus.Completed)
        {
            _progress = 100;
            _progressInput = 100;
        }
        _isDirty = true;
    }

    #region タグ

    /// <summary>タグ入力欄の文字列をタグとして追加し、入力欄をクリアする。</summary>
    private void AddTagFromInput()
    {
        var name = _tagInput.Trim();
        _tagInput = string.Empty;
        if (name.Length == 0 || _selectedTags.Contains(name)) return;
        _selectedTags = [.. _selectedTags, name];
        _isDirty = true;
    }

    /// <summary>タグ入力欄で Enter キーが押されたらタグを追加する。</summary>
    /// <param name="e">キーボードイベント。</param>
    private void HandleTagInputKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
            AddTagFromInput();
    }

    /// <summary>付与予定のタグから指定タグを外す。</summary>
    /// <param name="name">外すタグ名。</param>
    private void RemoveTag(string name)
    {
        _selectedTags = _selectedTags.Where(t => t != name).ToList();
        _isDirty = true;
    }

    #endregion

    /// <summary>未保存の変更がある場合は確認ダイアログを表示してからモーダルを閉じる。</summary>
    private async Task HandleClose()
    {
        if (_isDirty)
        {
            _showUnsavedDialog = true;
            return;
        }
        await OnClose.InvokeAsync();
    }

    /// <summary>未保存変更の破棄を確認してモーダルを閉じる。</summary>
    private async Task HandleUnsavedConfirm()
    {
        _showUnsavedDialog = false;
        _isDirty = false;
        await OnClose.InvokeAsync();
    }

    /// <summary>フォームを検証してタスクを保存する。</summary>
    private async Task HandleSave()
    {
        _formStatus = null;

        if (string.IsNullOrWhiteSpace(_name))
        {
            _formStatus = StatusMessage.Error("タスク名を入力してください");
            return;
        }

        if (!_isParent && _startDate is null)
        {
            _formStatus = StatusMessage.Error("開始日を入力してください");
            return;
        }

        if (_progress < 0 || _progress > 100)
        {
            _formStatus = StatusMessage.Error("進捗率は0〜100の範囲で入力してください");
            return;
        }

        var workDays = ParseWorkDays();
        var plannedWorkDays = ParsePlannedWorkDays();

        _disableSave = true;
        try
        {
            WbsTask saved;
            var newParentId = _parent?.Id;
            DateOnly? oldEndDate = Task?.EndDate;

            if (Task is null)
            {
                var siblings = AllTasks.Where(t => t.ParentId == newParentId).ToList();
                var sortOrder = siblings.Count > 0 ? siblings.Max(t => t.SortOrder) + 1 : 0;

                saved = await TaskRepo.CreateAsync(new WbsTask
                {
                    ProjectId = ProjectId,
                    ParentId = newParentId,
                    PredecessorId = _predecessor?.Id,
                    AssigneeId = _assignee?.Id,
                    Name = _name.Trim(),
                    WorkDays = workDays,
                    PlannedWorkDays = plannedWorkDays,
                    StartDate = _startDate,
                    EndDate = _endDate,
                    Status = _status,
                    Progress = _progress,
                    Notes = string.IsNullOrWhiteSpace(_notes) ? null : _notes.Trim(),
                    SortOrder = sortOrder
                });

                // 新規タスクの親になったタスクの日付をDBからクリアする
                if (newParentId.HasValue)
                {
                    var parentTask = AllTasks.FirstOrDefault(t => t.Id == newParentId.Value);
                    if (parentTask is not null && (parentTask.StartDate is not null || parentTask.EndDate is not null))
                    {
                        parentTask.StartDate = null;
                        parentTask.EndDate = null;
                        await TaskRepo.UpdateAsync(parentTask);
                    }
                }
            }
            else
            {
                if (Task.ParentId != newParentId)
                {
                    var siblings = AllTasks.Where(t => t.ParentId == newParentId && t.Id != Task.Id).ToList();
                    Task.SortOrder = siblings.Count > 0 ? siblings.Max(t => t.SortOrder) + 1 : 0;
                    Task.ParentId = newParentId;
                }
                Task.Name = _name.Trim();
                Task.AssigneeId = _assignee?.Id;
                Task.WorkDays = workDays;
                Task.PlannedWorkDays = plannedWorkDays;
                // 親タスクの日付はDBに保存しない
                Task.StartDate = _isParent ? null : _startDate;
                Task.EndDate = _isParent ? null : _endDate;
                Task.PredecessorId = _predecessor?.Id;
                Task.Status = _status;
                Task.Progress = _progress;
                Task.Notes = string.IsNullOrWhiteSpace(_notes) ? null : _notes.Trim();
                saved = await TaskRepo.UpdateAsync(Task);
            }

            // 入力欄に残っている未追加のタグ名も保存対象に含める
            AddTagFromInput();
            await TagRepo.SetTaskTagsAsync(ProjectId, saved.Id, _selectedTags);

            await ScheduleService.PropagateSuccessorsAsync(ProjectId, saved, oldEndDate);
            _isDirty = false;
            await OnSaved.InvokeAsync(saved);
        }
        catch (Exception ex)
        {
            _formStatus = StatusMessage.Error($"保存に失敗しました: {ex.Message}");
        }
        finally
        {
            _disableSave = false;
        }
    }

    /// <summary>タスク削除の確認ダイアログを表示する。</summary>
    private void HandleDeleteClick() => _showDeleteDialog = true;

    /// <summary>タスク削除の確認ダイアログで「削除」が押されたときの処理。</summary>
    private async Task HandleDeleteConfirm()
    {
        if (Task is null) return;
        var taskId = Task.Id;
        _showDeleteDialog = false;
        try
        {
            await TaskRepo.DeleteAsync(taskId);
            await OnDeleted.InvokeAsync(taskId);
        }
        catch (Exception ex)
        {
            _formStatus = StatusMessage.Error($"削除に失敗しました: {ex.Message}");
        }
    }
}
