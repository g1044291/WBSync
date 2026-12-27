using WBSync.Models;

namespace WBSync.Helpers;

/// <summary>
/// 先行タスクの終了日以前に開始日が設定されているタスクを求めるユーティリティ。
/// 日付は表示上の値（親タスクは子タスクから計算した値）で判定する。
/// </summary>
internal static class PredecessorConflictHelper
{
    /// <summary>開始日が先行タスクの終了日以前かどうかを判定する。</summary>
    /// <param name="start">タスクの開始日。</param>
    /// <param name="predecessor">先行タスクのノード。先行タスクがない場合は <see langword="null"/>。</param>
    /// <returns>先行タスクの情報。先行タスクがない・どちらかの日付が未設定・終了日より後に開始する場合は <see langword="null"/>。</returns>
    internal static PredecessorConflict? Find(DateOnly? start, TaskNode? predecessor)
        => predecessor?.DisplayEndDate is { } end && start <= end
            ? new PredecessorConflict(predecessor.Task.Name, end)
            : null;

    /// <summary>ツリー内の全タスクから、先行タスクの終了日以前に開始するタスクを求める。</summary>
    /// <param name="roots">1つのプロジェクトのルートノード群。</param>
    /// <returns>該当するタスクのIDと、その先行タスクの情報。</returns>
    internal static Dictionary<int, PredecessorConflict> BuildConflicts(List<TaskNode> roots)
    {
        var nodes = TaskTreeHelper.GetAllNodesInDisplayOrder(roots).ToDictionary(n => n.Task.Id);
        var conflicts = new Dictionary<int, PredecessorConflict>();
        foreach (var node in nodes.Values)
        {
            if (node.Task.PredecessorId is { } predecessorId
                && Find(node.DisplayStartDate, nodes.GetValueOrDefault(predecessorId)) is { } conflict)
                conflicts[node.Task.Id] = conflict;
        }
        return conflicts;
    }
}
