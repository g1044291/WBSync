using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Helpers;

/// <summary>ガントチャートの列ごとの絞り込みのユーティリティ。表示上の絞り込みのみで、データには影響しない。</summary>
internal static class GanttFilterHelper
{
    #region 判定

    /// <summary>
    /// すべての条件に一致するリーフタスクと、そのルートまでの祖先タスクのIDセットを返す。
    /// タグは祖先タスクに付いたものも一致扱いとする。
    /// </summary>
    /// <param name="filter">絞り込み条件。</param>
    /// <param name="roots">ルートノード群。</param>
    /// <param name="tagNamesByTaskId">タスクIDをキー、付与タグ名のリストを値とする辞書。</param>
    /// <param name="assigneeNames">担当者IDから担当者名への対応表。ない担当者は「未設定」として扱う。</param>
    /// <param name="getDates">リーフタスクの判定に使う開始日・終了日を返す関数。</param>
    /// <returns>表示を維持するタスクIDのセット。絞り込み中でない場合は <see langword="null"/>。</returns>
    internal static HashSet<int>? BuildKeepSet(
        GanttColumnFilter filter,
        List<TaskNode> roots,
        IReadOnlyDictionary<int, List<string>> tagNamesByTaskId,
        IReadOnlyDictionary<int, string> assigneeNames,
        Func<WbsTask, (DateOnly? Start, DateOnly? End)> getDates)
    {
        if (!GanttFilterKindExtensions.All.Any(filter.IsActive)) return null;

        var keep = new HashSet<int>();
        foreach (var root in roots)
            Collect(root, [], false);
        return keep;

        bool Collect(TaskNode node, IReadOnlyList<string> inheritedTags, bool isAncestorSelected)
        {
            var tags = tagNamesByTaskId.TryGetValue(node.Task.Id, out var own) ? [.. inheritedTags, .. own] : inheritedTags;
            var isSelected = isAncestorSelected || filter.TaskIds is null || filter.TaskIds.Contains(node.Task.Id);

            var isKept = false;
            if (node.HasChildren)
            {
                foreach (var child in node.Children)
                    isKept |= Collect(child, tags, isSelected);
            }
            else
            {
                isKept = isSelected && MatchesTags(tags) && MatchesTask(node.Task);
            }

            if (isKept) keep.Add(node.Task.Id);
            return isKept;
        }

        bool MatchesTags(IReadOnlyList<string> tags)
            => filter.TagNames is null
               || (tags.Count == 0 ? filter.TagNames.Contains(GanttColumnFilter.NoTag) : tags.Any(filter.TagNames.Contains));

        bool MatchesTask(WbsTask task)
        {
            var assigneeId = task.AssigneeId is { } id && assigneeNames.ContainsKey(id) ? task.AssigneeId : null;
            var (start, end) = getDates(task);
            return (filter.AssigneeIds?.Contains(assigneeId) ?? true)
                   && (filter.Statuses?.Contains(task.Status) ?? true)
                   && (filter.StartDate?.Matches(start) ?? true)
                   && (filter.EndDate?.Matches(end) ?? true)
                   && (filter.Progress?.Matches(task.Progress) ?? true);
        }
    }

    #endregion

    #region タスクの選択

    /// <summary>選択中のタスクIDから、選択されているリーフタスクのIDを求める。</summary>
    /// <param name="roots">ルートノード群。</param>
    /// <param name="selectedTaskIds">選択中のタスクID（<see cref="GanttColumnFilter.TaskIds"/>）。<see langword="null"/> の場合はすべて選択。</param>
    /// <returns>選択されているリーフタスクのIDセット。</returns>
    internal static HashSet<int> GetSelectedLeafIds(List<TaskNode> roots, IReadOnlySet<int>? selectedTaskIds)
    {
        var leafIds = new HashSet<int>();
        Collect(roots, selectedTaskIds is null);
        return leafIds;

        void Collect(List<TaskNode> nodes, bool isAncestorSelected)
        {
            foreach (var node in nodes)
            {
                var isSelected = isAncestorSelected || selectedTaskIds!.Contains(node.Task.Id);
                if (node.HasChildren)
                    Collect(node.Children, isSelected);
                else if (isSelected)
                    leafIds.Add(node.Task.Id);
            }
        }
    }

    /// <summary>選択されているリーフタスクから、絞り込み条件に持たせるタスクIDを求める。</summary>
    /// <param name="roots">ルートノード群。</param>
    /// <param name="selectedLeafIds">選択されているリーフタスクのIDセット。</param>
    /// <returns>選択されているリーフタスクと、配下がすべて選択されている親タスクのIDセット。全タスクが選択されている場合は <see langword="null"/>。</returns>
    internal static HashSet<int>? BuildTaskSelection(List<TaskNode> roots, IReadOnlySet<int> selectedLeafIds)
    {
        var selected = new HashSet<int>();
        var isAllSelected = true;
        foreach (var root in roots)
            isAllSelected &= Collect(root);
        return isAllSelected ? null : selected;

        bool Collect(TaskNode node)
        {
            var isSelected = true;
            if (node.HasChildren)
            {
                foreach (var child in node.Children)
                    isSelected &= Collect(child);
            }
            else
            {
                isSelected = selectedLeafIds.Contains(node.Task.Id);
            }

            if (isSelected) selected.Add(node.Task.Id);
            return isSelected;
        }
    }

    #endregion

    #region 条件の整理・表示

    /// <summary>
    /// タスク・タグ・担当者の変更後に、存在しなくなった選択肢を条件から取り除く。
    /// 選択していたものがすべてなくなった場合は、その条件を解除する。
    /// </summary>
    /// <param name="filter">絞り込み条件。</param>
    /// <param name="roots">ルートノード群。</param>
    /// <param name="tagOptions">選択できるタグ名（「タグなし」を含む）。</param>
    /// <param name="assigneeOptions">選択できる担当者ID（「未設定」を含む）。</param>
    /// <returns>整理後の絞り込み条件。</returns>
    internal static GanttColumnFilter Normalize(
        GanttColumnFilter filter,
        List<TaskNode> roots,
        IReadOnlyCollection<string> tagOptions,
        IReadOnlyCollection<int?> assigneeOptions)
    {
        var taskIds = filter.TaskIds;
        if (taskIds is { Count: > 0 })
        {
            var leafIds = GetSelectedLeafIds(roots, taskIds);
            taskIds = leafIds.Count == 0 ? null : BuildTaskSelection(roots, leafIds);
        }

        return filter with
        {
            TaskIds = taskIds,
            TagNames = NormalizeSelection(filter.TagNames, tagOptions),
            AssigneeIds = NormalizeSelection(filter.AssigneeIds, assigneeOptions),
        };
    }

    /// <summary>選択肢の一覧にない値を選択から取り除く。</summary>
    /// <typeparam name="TValue">選択肢の値の型。</typeparam>
    /// <param name="selected">選択中の値。</param>
    /// <param name="options">選択肢の一覧。</param>
    /// <returns>整理後の選択。すべてなくなった場合・すべて選択されている場合は <see langword="null"/>。</returns>
    private static IReadOnlySet<TValue>? NormalizeSelection<TValue>(IReadOnlySet<TValue>? selected, IReadOnlyCollection<TValue> options)
    {
        if (selected is null || selected.Count == 0) return selected;
        var remaining = options.Where(selected.Contains).ToHashSet();
        return remaining.Count == 0 || remaining.Count == options.Count ? null : remaining;
    }

    /// <summary>絞り込み中の条件の内容を表す文を返す（例: 「担当者: 山田・佐藤」）。</summary>
    /// <param name="filter">絞り込み条件。</param>
    /// <param name="kind">対象の絞り込みの種類（絞り込み中のもの）。</param>
    /// <param name="roots">ルートノード群。</param>
    /// <param name="tagOptions">タグの選択肢（表示順）。</param>
    /// <param name="assigneeOptions">担当者の選択肢（表示順）。</param>
    /// <returns>条件の内容。</returns>
    internal static string Describe(
        GanttColumnFilter filter,
        GanttFilterKind kind,
        List<TaskNode> roots,
        IReadOnlyList<FilterOption<string>> tagOptions,
        IReadOnlyList<FilterOption<int?>> assigneeOptions)
    {
        var content = kind switch
        {
            GanttFilterKind.TaskName => GetSelectedLeafIds(roots, filter.TaskIds) is { Count: > 0 } leafIds
                ? $"{leafIds.Count}件を選択"
                : "選択なし",
            GanttFilterKind.Tag => JoinSelected(tagOptions, filter.TagNames),
            GanttFilterKind.Assignee => JoinSelected(assigneeOptions, filter.AssigneeIds),
            GanttFilterKind.Status => JoinSelected(StatusOptions, filter.Statuses),
            GanttFilterKind.Progress => $"{filter.Progress?.Min ?? 0}〜{filter.Progress?.Max ?? 100}%",
            GanttFilterKind.StartDate => DescribeDateRange(filter.StartDate),
            GanttFilterKind.EndDate => DescribeDateRange(filter.EndDate),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
        return $"{kind.ToDisplayName()}: {content}";
    }

    /// <summary>ステータスの選択肢（表示順）。</summary>
    internal static IReadOnlyList<FilterOption<WbsTaskStatus>> StatusOptions { get; } =
        WbsTaskStatusExtensions.All.Select(s => new FilterOption<WbsTaskStatus>(s, s.ToDisplayName())).ToList();

    /// <summary>選択中の選択肢の表示名をつなげて返す。</summary>
    /// <typeparam name="TValue">選択肢の値の型。</typeparam>
    /// <param name="options">選択肢の一覧（表示順）。</param>
    /// <param name="selected">選択中の値。</param>
    /// <returns>「・」でつなげた表示名。何も選択していない場合は「選択なし」。</returns>
    private static string JoinSelected<TValue>(IReadOnlyList<FilterOption<TValue>> options, IReadOnlySet<TValue>? selected)
    {
        var labels = options.Where(o => selected?.Contains(o.Value) ?? true).Select(o => o.Label).ToList();
        return labels.Count == 0 ? "選択なし" : string.Join("・", labels);
    }

    /// <summary>日付の期間を表す文を返す。</summary>
    /// <param name="range">日付の期間。</param>
    /// <returns>「2026/12/1〜2027/1/8」形式の文。未設定のタスクを除く場合はその旨を付ける。</returns>
    private static string DescribeDateRange(DateRangeFilter? range)
    {
        if (range is null) return string.Empty;
        if (range.From is null && range.To is null) return "未設定を除く";
        var period = $"{range.From?.ToString("yyyy/M/d")}〜{range.To?.ToString("yyyy/M/d")}";
        return range.IncludesUnset ? period : $"{period}（未設定を除く）";
    }

    #endregion
}
