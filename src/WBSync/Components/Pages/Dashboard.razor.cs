using Microsoft.AspNetCore.Components;
using WBSync.Helpers;
using WBSync.Models;

namespace WBSync.Components.Pages;

/// <summary>ダッシュボード画面のコードビハインド。</summary>
public partial class Dashboard
{
    /// <summary>表示するプロジェクトID。</summary>
    [Parameter] public int ProjectId { get; set; }

    private string _projectName = string.Empty;
    private List<WbsTask> _allTasks = [];
    private List<WorkLog> _allWorkLogs = [];
    private List<Assignee> _allAssignees = [];
    private List<WorkLog> _effectiveWorkLogs = [];
    private List<AssigneeSummary> _summaries = [];
    private AssigneeSummaryTotal _total = new(null, null, null, null, 0, null, null);
    private readonly Dictionary<int, List<AssigneeTaskRow>> _taskRowsByAssigneeId = [];
    private readonly HashSet<int> _expandedAssigneeIds = [];

    /// <summary>集計カードの対象となるリーフタスク（全期間）。</summary>
    private List<WbsTask> _leafTasks = [];

    /// <summary>タスクIDをキーとした実績合計（人日、全期間）の辞書。集計カードの前倒し/遅れの算出に使用する。</summary>
    private Dictionary<int, double> _actualByTaskId = [];

    /// <summary>月別カードに表示する月（その月の1日）。</summary>
    private DateOnly _summaryMonth;

    /// <summary>月別カードの集計結果。読み込みが終わるまでは <see langword="null"/>。</summary>
    private TaskSummary? _monthSummary;

    /// <summary>全体カードの集計結果。読み込みが終わるまでは <see langword="null"/>。</summary>
    private TaskSummary? _overallSummary;

    /// <summary>フェーズ別カードの集計結果。フェーズがない場合は <see langword="null"/>（カードを表示しない）。</summary>
    private TaskSummary? _phaseSummary;

    /// <summary>機能別（タグ）カードの集計結果。タグがない場合は <see langword="null"/>（カードを表示しない）。</summary>
    private TaskSummary? _tagSummary;

    /// <summary>終了日が未設定で、どの月にも含まれないリーフタスクの件数。</summary>
    private int _unscheduledCount;

    /// <summary>全期間の予実推移グラフのデータ点。初期表示時に1回だけ算出する。</summary>
    private List<ProgressChartPoint> _allChartPoints = [];

    /// <summary>集計期間で絞り込んだ予実推移グラフのデータ点（グラフに渡す値）。</summary>
    private List<ProgressChartPoint> _chartPoints = [];
    private List<AssigneeColor> _assigneeColors = [];
    private DateOnly _today = DateOnly.FromDateTime(DateTime.Today);

    /// <summary>全体共通休日の日付一覧。日別実績グラフの休日行の色分けに使用する。</summary>
    private HashSet<DateOnly> _globalHolidays = [];

    /// <summary>集計期間の開始日。<see langword="null"/> の場合は下限なし。</summary>
    private DateOnly? _periodStart;

    /// <summary>集計期間の終了日。<see langword="null"/> の場合は上限なし。</summary>
    private DateOnly? _periodEnd;

    /// <summary>集計期間が指定されている（開始日・終了日のいずれかが設定されている）場合は <see langword="true"/>。</summary>
    /// <remarks>期間指定時は「期間内に記録された実績のみ」を集計し、予定工数・遅れは表示しない。</remarks>
    private bool PeriodSpecified => _periodStart is not null || _periodEnd is not null;

    /// <summary>月別カードの見出し。当月の場合は「（当月）」を付ける。</summary>
    private string SummaryMonthText
        => $"{_summaryMonth:yyyy年M月}{(_summaryMonth == FirstDayOfMonth(_today) ? "（当月）" : "")}";

    /// <summary>集計期間の指定内容を説明する文言（期間指定時のヘッダー表示用）。</summary>
    private string PeriodRangeText => (_periodStart, _periodEnd) switch
    {
        ({ } s, { } e) => $"{s:yyyy/MM/dd} 〜 {e:yyyy/MM/dd}",
        ({ } s, null) => $"{s:yyyy/MM/dd} 以降",
        (null, { } e) => $"{e:yyyy/MM/dd} まで",
        _ => "全期間"
    };

    /// <inheritdoc/>
    protected override async Task OnInitializedAsync()
    {
        var projects = await ProjectRepo.GetAllAsync();
        var project = projects.FirstOrDefault(p => p.Id == ProjectId);
        if (project is null) { Nav.NavigateTo("/"); return; }
        _projectName = project.Name;

        _allTasks = await TaskRepo.GetByProjectAsync(ProjectId);
        _allWorkLogs = await WorkLogRepo.GetByProjectAsync(ProjectId);
        _allAssignees = await AssigneeRepo.GetByProjectAsync(ProjectId);

        await BuildChartAsync();
        await BuildSummaryCardsAsync();
        Recalculate();
    }

    /// <summary>
    /// 全体休日・全担当者の個人休日を読み込み、予実推移グラフのデータ点を算出する。
    /// 全期間分を初期表示時に1回だけ算出し、集計期間による絞り込みは <see cref="Recalculate"/> で行う。
    /// </summary>
    private async Task BuildChartAsync()
    {
        var globalHolidays = (await GlobalHolidayRepo.GetAllAsync())
            .Select(h => h.Date)
            .ToHashSet();
        _globalHolidays = globalHolidays;

        var assigneeHolidays = new Dictionary<int, IReadOnlySet<DateOnly>>();
        foreach (var assignee in _allAssignees)
        {
            var ah = await AssigneeHolidayRepo.GetEffectiveDatesByAssigneeAsync(assignee.Id);
            assigneeHolidays[assignee.Id] = ah.ToHashSet();
        }

        _today = DateOnly.FromDateTime(DateTime.Today);
        _allChartPoints = ProgressChartHelper.BuildPoints(_allTasks, _allWorkLogs, globalHolidays, assigneeHolidays, _today);
        _assigneeColors = AssigneeColorHelper.BuildColors(
            _allAssignees.OrderBy(a => a.Name, StringComparer.Ordinal).Select(a => (a.Id, a.Name)));
    }

    #region 集計カード

    /// <summary>タグを読み込み、集計カード（月別・全体・フェーズ別・機能別）の集計結果を算出する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    /// <remarks>集計期間の指定は反映せず、常に全期間のタスク・実績で集計する。</remarks>
    private async Task BuildSummaryCardsAsync()
    {
        var tagNamesByTaskId = await TagRepo.GetTagNamesByTaskAsync(ProjectId);
        var roots = TaskTreeHelper.BuildTree(_allTasks);
        _leafTasks = TaskSummaryHelper.GetLeafTasks(roots);
        _actualByTaskId = _allWorkLogs
            .GroupBy(w => w.TaskId)
            .ToDictionary(g => g.Key, g => PersonDayHelper.ToPersonDays(g.Sum(w => w.Minutes)));
        _unscheduledCount = _leafTasks.Count(t => t.EndDate is null);

        _overallSummary = TaskSummaryHelper.BuildByAssignee(_leafTasks, _allAssignees, _actualByTaskId);
        _phaseSummary = TaskSummaryHelper.BuildByPhase(roots, _actualByTaskId);
        _tagSummary = TaskSummaryHelper.BuildByTag(_allTasks, roots, tagNamesByTaskId, _actualByTaskId);

        _summaryMonth = FirstDayOfMonth(_today);
        BuildMonthSummary();
    }

    /// <summary>表示中の月に終了日があるリーフタスクで、月別カードの集計結果を算出する。</summary>
    private void BuildMonthSummary()
    {
        var nextMonth = _summaryMonth.AddMonths(1);
        var monthTasks = _leafTasks.Where(t => t.EndDate >= _summaryMonth && t.EndDate < nextMonth).ToList();
        _monthSummary = TaskSummaryHelper.BuildByAssignee(monthTasks, _allAssignees, _actualByTaskId);
    }

    /// <summary>月別カードに表示する月を移動する。</summary>
    /// <param name="offset">移動する月数。前の月は -1、次の月は 1。</param>
    private void MoveMonth(int offset)
    {
        _summaryMonth = _summaryMonth.AddMonths(offset);
        BuildMonthSummary();
    }

    /// <summary>指定した日付が属する月の1日を返す。</summary>
    /// <param name="date">日付。</param>
    /// <returns>その月の1日。</returns>
    private static DateOnly FirstDayOfMonth(DateOnly date) => new(date.Year, date.Month, 1);

    #endregion

    /// <summary>担当者の表示色を返す。</summary>
    /// <param name="assigneeId">担当者ID。</param>
    /// <returns>表示色（CSS のカラー値）。割り当てがない場合は「担当者なし」の色。</returns>
    private string GetAssigneeColor(int assigneeId)
        => _assigneeColors.FirstOrDefault(c => c.AssigneeId == assigneeId)?.Color ?? AssigneeColorHelper.UnassignedColor;

    /// <summary>現在の集計期間設定で予実推移グラフ・担当者別集計・合計・展開済みタスクツリーを再計算する。</summary>
    /// <remarks>
    /// 期間指定時は期間内の実績のみを集計し、予定工数・遅れは算出しない。
    /// グラフは期間内のデータ点に絞り込み、累積値を期間開始日から0で積み上げ直す。
    /// </remarks>
    private void Recalculate()
    {
        _chartPoints = ProgressChartHelper.FilterByPeriod(_allChartPoints, _periodStart, _periodEnd);

        _effectiveWorkLogs = AssigneeSummaryHelper.FilterByPeriod(_allWorkLogs, _periodStart, _periodEnd);
        var includePlanned = !PeriodSpecified;

        _summaries = AssigneeSummaryHelper.BuildSummaries(_allTasks, _effectiveWorkLogs, _allAssignees, includePlanned);
        _total = AssigneeSummaryHelper.BuildTotal(_summaries, includePlanned);

        _taskRowsByAssigneeId.Clear();
        foreach (var assigneeId in _expandedAssigneeIds)
            _taskRowsByAssigneeId[assigneeId] = AssigneeSummaryHelper.BuildAssigneeTaskRows(_allTasks, _effectiveWorkLogs, assigneeId, includePlanned);
    }

    /// <summary>集計期間の開始日が変更されたときに呼び出す。</summary>
    /// <param name="value">新しい開始日。クリア時は <see langword="null"/>。</param>
    private void OnPeriodStartChanged(DateOnly? value)
    {
        _periodStart = value;
        Recalculate();
    }

    /// <summary>集計期間の終了日が変更されたときに呼び出す。</summary>
    /// <param name="value">新しい終了日。クリア時は <see langword="null"/>。</param>
    private void OnPeriodEndChanged(DateOnly? value)
    {
        _periodEnd = value;
        Recalculate();
    }

    /// <summary>集計期間の指定を解除し、全期間表示に戻す。</summary>
    private void ClearPeriod()
    {
        _periodStart = null;
        _periodEnd = null;
        Recalculate();
    }

    /// <summary>担当者行のタスクツリー展開状態を切り替える。初回展開時はタスクツリーを構築する。</summary>
    /// <param name="summary">対象担当者の集計結果。</param>
    private void ToggleExpand(AssigneeSummary summary)
    {
        if (!_expandedAssigneeIds.Add(summary.AssigneeId))
        {
            _expandedAssigneeIds.Remove(summary.AssigneeId);
            _taskRowsByAssigneeId.Remove(summary.AssigneeId);
            return;
        }

        _taskRowsByAssigneeId[summary.AssigneeId] = AssigneeSummaryHelper.BuildAssigneeTaskRows(
            _allTasks, _effectiveWorkLogs, summary.AssigneeId, !PeriodSpecified);
    }

    /// <summary>開始日・終了日を「M/d〜M/d」形式の期間文字列にフォーマットする。</summary>
    /// <param name="start">開始日。未設定の場合は <see langword="null"/>。</param>
    /// <param name="end">終了日。未設定の場合は <see langword="null"/>。</param>
    /// <returns>「M/d〜M/d」形式の文字列。両端とも未設定の場合は "-"。</returns>
    private static string FormatPeriod(DateOnly? start, DateOnly? end)
        => start is null && end is null
            ? "-"
            : $"{FormatDate(start)}〜{FormatDate(end)}";

    /// <summary>日付を表示用にフォーマットする。</summary>
    /// <param name="date">日付。未設定の場合は <see langword="null"/>。</param>
    /// <returns>M/d 形式の文字列。未設定の場合は "-"。</returns>
    private static string FormatDate(DateOnly? date) => date?.ToString("M/d") ?? "-";

    /// <summary>工数（人日）を表示用にフォーマットする。単位「人日」を付与する。</summary>
    /// <param name="value">工数（人日）。<see langword="null"/> の場合は "-"。</param>
    /// <returns>「n人日」形式の文字列。算出不可の場合は "-"。</returns>
    private static string FormatWorkDays(double? value)
        => value.HasValue ? $"{PersonDayHelper.FormatWorkDays(value)}人日" : "-";

    /// <summary>遅れ（人日）を表示用にフォーマットする。</summary>
    /// <param name="delayWorkDays">前倒し/遅れ（プラス＝遅れ、マイナス＝前倒し）。<see langword="null"/> の場合は "-"。</param>
    /// <returns>プラスは「+n人日（遅れ）」、マイナスは「-n人日（前倒し）」、0は「0人日」、算出不可は「-」。</returns>
    private static string FormatDelay(double? delayWorkDays) => delayWorkDays switch
    {
        null => "-",
        > 0 => $"+{PersonDayHelper.FormatWorkDays(delayWorkDays)}人日（遅れ）",
        < 0 => $"{PersonDayHelper.FormatWorkDays(delayWorkDays)}人日（前倒し）",
        _ => "0人日"
    };

    /// <summary>ガントチャート画面に戻る。</summary>
    private void GoBack() => Nav.NavigateTo($"/gantt/{ProjectId}");
}
