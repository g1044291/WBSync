using WBSync.Models;

namespace WBSync.Helpers;

/// <summary>タグによるタスク絞り込みのユーティリティ。表示上の絞り込みのみで、データには影響しない。</summary>
internal static class TagFilterHelper
{
    /// <summary>
    /// 指定タグに一致するタスクIDのセットを返す。
    /// タスク自身にタグが付いている場合に加え、祖先タスクのいずれかにタグが付いている場合も一致扱いとする。
    /// </summary>
    /// <param name="allTasks">プロジェクト内の全タスク。</param>
    /// <param name="tagNamesByTaskId">タスクIDをキー、付与タグ名のリストを値とする辞書。</param>
    /// <param name="tagName">絞り込むタグ名。</param>
    /// <returns>一致するタスクIDのセット。</returns>
    internal static HashSet<int> BuildMatchedTaskIds(
        List<WbsTask> allTasks,
        IReadOnlyDictionary<int, List<string>> tagNamesByTaskId,
        string tagName)
    {
        var taskById = allTasks.ToDictionary(t => t.Id);
        var matched = new HashSet<int>();

        foreach (var task in allTasks)
        {
            int? id = task.Id;
            var depth = 0;
            // 自身から祖先へ辿り、いずれかにタグが付いていれば一致（循環データへの防御として深さを制限）
            while (id.HasValue && depth++ <= allTasks.Count)
            {
                if (tagNamesByTaskId.TryGetValue(id.Value, out var names) && names.Contains(tagName))
                {
                    matched.Add(task.Id);
                    break;
                }
                id = taskById.TryGetValue(id.Value, out var t) ? t.ParentId : null;
            }
        }

        return matched;
    }

    /// <summary>
    /// 一致するリーフタスクと、そのルートまでの祖先タスクのIDセットを返す。
    /// 一致するリーフを子孫に持たない親タスクは含まれない。
    /// </summary>
    /// <param name="allTasks">プロジェクト内の全タスク（祖先を辿るために使用）。</param>
    /// <param name="roots">ルートノード群。</param>
    /// <param name="matchedTaskIds">一致するタスクIDのセット（<see cref="BuildMatchedTaskIds"/> の結果）。</param>
    /// <returns>表示を維持するタスクIDのセット。</returns>
    internal static HashSet<int> BuildKeepSet(
        List<WbsTask> allTasks,
        List<TaskNode> roots,
        IReadOnlySet<int> matchedTaskIds)
    {
        var taskById = allTasks.ToDictionary(t => t.Id);
        var keep = new HashSet<int>();

        foreach (var leaf in TaskTreeHelper.GetAllLeafNodes(roots))
        {
            if (!matchedTaskIds.Contains(leaf.Task.Id)) continue;

            int? id = leaf.Task.Id;
            while (id.HasValue && keep.Add(id.Value))
                id = taskById.TryGetValue(id.Value, out var t) ? t.ParentId : null;
        }

        return keep;
    }
}
