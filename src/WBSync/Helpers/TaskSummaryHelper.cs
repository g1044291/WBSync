using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Helpers;

/// <summary>ダッシュボードの集計カード（月別・全体・フェーズ別・タグ別）向けのタスク集計ユーティリティ。</summary>
internal static class TaskSummaryHelper
{
    /// <summary>担当者・フェーズ・タグが未設定のタスクをまとめる行の見出し。</summary>
    internal const string UnsetName = "未設定";

    /// <summary>合計行の見出し。</summary>
    private const string TotalName = "合計";

    /// <summary>
    /// リーフタスクを現在の担当者ごとに集計する。行は担当者名順とし、対象タスクのない担当者は含めない。
    /// 担当者が未設定のタスクがある場合は、末尾の「未設定」行にまとめる。
    /// </summary>
    /// <param name="leafTasks">集計対象のリーフタスク。</param>
    /// <param name="assignees">プロジェクト内の全担当者。</param>
    /// <param name="actualByTaskId">タスクIDをキーとした実績合計（人日）の辞書。</param>
    /// <returns>担当者別の集計結果。</returns>
    internal static TaskSummary BuildByAssignee(
        IReadOnlyCollection<WbsTask> leafTasks,
        IEnumerable<Assignee> assignees,
        IReadOnlyDictionary<int, double> actualByTaskId)
    {
        var groups = assignees
            .OrderBy(a => a.Name, StringComparer.Ordinal)
            .Select(a => (a.Name, Tasks: leafTasks.Where(t => t.AssigneeId == a.Id).ToList()))
            .Append((Name: UnsetName, Tasks: leafTasks.Where(t => t.AssigneeId is null).ToList()));
        return BuildSummary(groups, leafTasks, actualByTaskId);
    }

    /// <summary>
    /// 子タスクを持つ最上位タスクをフェーズとみなし、配下のリーフタスクをフェーズごとに集計する。行はWBS順とする。
    /// 子タスクを持たない最上位タスクは、末尾の「未設定」行にまとめる。
    /// </summary>
    /// <param name="roots">ルートノード群（WBS順）。</param>
    /// <param name="actualByTaskId">タスクIDをキーとした実績合計（人日）の辞書。</param>
    /// <returns>フェーズ別の集計結果。フェーズが1つもない場合は <see langword="null"/>。</returns>
    internal static TaskSummary? BuildByPhase(
        List<TaskNode> roots,
        IReadOnlyDictionary<int, double> actualByTaskId)
    {
        if (!roots.Any(r => r.HasChildren)) return null;

        var groups = roots
            .Where(r => r.HasChildren)
            .Select(r => (r.Task.Name, Tasks: GetLeafTasks(r.Children)))
            .Append((Name: UnsetName, Tasks: roots.Where(r => !r.HasChildren).Select(r => r.Task).ToList()));
        return BuildSummary(groups, GetLeafTasks(roots), actualByTaskId);
    }

    /// <summary>
    /// リーフタスクをタグごとに集計する。行はタグ名順とする。
    /// 祖先タスクに付いたタグも一致扱いとし（<see cref="TagFilterHelper.BuildMatchedTaskIds"/>）、
    /// 複数のタグに一致するタスクは各行に数える（合計行では1回だけ数える）。
    /// どのタグにも一致しないタスクは、末尾の「未設定」行にまとめる。
    /// </summary>
    /// <param name="allTasks">プロジェクト内の全タスク。</param>
    /// <param name="roots">ルートノード群。</param>
    /// <param name="tagNamesByTaskId">タスクIDをキー、付与タグ名のリストを値とする辞書。</param>
    /// <param name="actualByTaskId">タスクIDをキーとした実績合計（人日）の辞書。</param>
    /// <returns>タグ別の集計結果。タグが1つも付与されていない場合は <see langword="null"/>。</returns>
    internal static TaskSummary? BuildByTag(
        List<WbsTask> allTasks,
        List<TaskNode> roots,
        IReadOnlyDictionary<int, List<string>> tagNamesByTaskId,
        IReadOnlyDictionary<int, double> actualByTaskId)
    {
        var tagNames = tagNamesByTaskId.Values
            .SelectMany(names => names)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();
        if (tagNames.Count == 0) return null;

        var leafTasks = GetLeafTasks(roots);
        var taggedIds = new HashSet<int>();
        var groups = new List<(string Name, List<WbsTask> Tasks)>();
        foreach (var tagName in tagNames)
        {
            var matchedIds = TagFilterHelper.BuildMatchedTaskIds(allTasks, tagNamesByTaskId, tagName);
            groups.Add((tagName, leafTasks.Where(t => matchedIds.Contains(t.Id)).ToList()));
            taggedIds.UnionWith(matchedIds);
        }
        groups.Add((UnsetName, leafTasks.Where(t => !taggedIds.Contains(t.Id)).ToList()));

        return BuildSummary(groups, leafTasks, actualByTaskId);
    }

    /// <summary>ノード群の配下にあるリーフタスクをすべて取得する。</summary>
    /// <param name="nodes">対象のノード群。</param>
    /// <returns>リーフタスクの一覧。</returns>
    internal static List<WbsTask> GetLeafTasks(List<TaskNode> nodes)
        => TaskTreeHelper.GetAllLeafNodes(nodes).Select(n => n.Task).ToList();

    /// <summary>グループ分け済みのタスクから、行の一覧と合計行を作成する。対象タスクのないグループは含めない。</summary>
    /// <param name="groups">行の見出しと対象タスクの組（表示順）。</param>
    /// <param name="allLeafTasks">合計行の対象とするリーフタスク（重複なし）。</param>
    /// <param name="actualByTaskId">タスクIDをキーとした実績合計（人日）の辞書。</param>
    /// <returns>集計結果。</returns>
    private static TaskSummary BuildSummary(
        IEnumerable<(string Name, List<WbsTask> Tasks)> groups,
        IReadOnlyCollection<WbsTask> allLeafTasks,
        IReadOnlyDictionary<int, double> actualByTaskId)
        => new(
            groups.Where(g => g.Tasks.Count > 0).Select(g => BuildRow(g.Name, g.Tasks, actualByTaskId)).ToList(),
            BuildRow(TotalName, allLeafTasks, actualByTaskId));

    /// <summary>1行分の件数・進捗率・前倒し/遅れを算出する。</summary>
    /// <param name="name">行の見出し。</param>
    /// <param name="tasks">対象のリーフタスク。</param>
    /// <param name="actualByTaskId">タスクIDをキーとした実績合計（人日）の辞書。</param>
    /// <returns>集計行。</returns>
    /// <remarks>前倒し/遅れは、浮動小数の誤差で0が「+0」「-0」と表示されないよう、表示桁（小数第4位）に丸める。</remarks>
    private static TaskSummaryRow BuildRow(
        string name,
        IReadOnlyCollection<WbsTask> tasks,
        IReadOnlyDictionary<int, double> actualByTaskId)
    {
        var delay = tasks.Sum(t => AssigneeSummaryHelper.CalcTaskDelayWorkDays(t, actualByTaskId.GetValueOrDefault(t.Id)) ?? 0);
        return new TaskSummaryRow(
            name,
            tasks.Count,
            tasks.Count(t => t.Status == WbsTaskStatus.Completed),
            tasks.Count(t => t.Status == WbsTaskStatus.InProgress),
            tasks.Count(t => t.Status == WbsTaskStatus.NotStarted),
            tasks.Count(t => t.Status == WbsTaskStatus.OnHold),
            CalcProgress(tasks),
            Math.Round(delay, 4));
    }

    /// <summary>
    /// 予定工数で重み付けした進捗率の平均を算出する。ステータス「完了」のタスクは100%とみなす。
    /// 予定工数が未設定のタスクを含む場合、または予定工数の合計が0の場合は、件数での単純平均とする。
    /// </summary>
    /// <param name="tasks">対象のリーフタスク。</param>
    /// <returns>進捗率（0〜100）。対象タスクがない場合は <see langword="null"/>。</returns>
    internal static double? CalcProgress(IReadOnlyCollection<WbsTask> tasks)
    {
        if (tasks.Count == 0) return null;

        var plannedTotal = tasks.Sum(t => t.PlannedWorkDays ?? 0);
        return tasks.Any(t => t.PlannedWorkDays is null) || plannedTotal <= 0
            ? tasks.Average(t => (double)EffectiveProgress(t))
            : tasks.Sum(t => t.PlannedWorkDays!.Value * EffectiveProgress(t)) / plannedTotal;
    }

    /// <summary>集計に使うタスクの進捗率を返す。</summary>
    /// <param name="task">対象のリーフタスク。</param>
    /// <returns>ステータス「完了」は100、それ以外は入力された進捗率。</returns>
    private static int EffectiveProgress(WbsTask task)
        => task.Status == WbsTaskStatus.Completed ? 100 : task.Progress;
}
