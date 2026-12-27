using WBSync.Models;

namespace WBSync.Helpers;

/// <summary>稼働時間カレンダー（プロジェクト単位・横断）の表示範囲と行を組み立てるユーティリティ。</summary>
internal static class WorkloadCalendarHelper
{
    /// <summary>
    /// カレンダーに表示する日付範囲を算出する。
    /// 開始日〜（タスク終了日の最大値＋30日）を基準とし、実績ログの記録日がその範囲外にある場合は範囲を広げる
    /// （入力漏れの把握という画面の目的上、記録済みの実績を必ず表示範囲に含めるため）。
    /// </summary>
    /// <param name="startDate">プロジェクト開始日。複数プロジェクトの場合はその最小値。</param>
    /// <param name="tasks">対象プロジェクトの全タスク。</param>
    /// <param name="workLogs">対象プロジェクトの全実績ログ。</param>
    /// <returns>表示対象の開始日と終了日（いずれも表示範囲に含む）。</returns>
    internal static (DateOnly Start, DateOnly End) BuildDayRange(DateOnly startDate, List<WbsTask> tasks, List<WorkLog> workLogs)
    {
        var start = startDate;
        var end = (tasks.Max(t => t.EndDate) ?? start).AddDays(30);

        foreach (var log in workLogs)
        {
            if (log.Date < start) start = log.Date;
            if (log.Date > end) end = log.Date;
        }

        return (start, end);
    }

    /// <summary>担当者1人につき1行を作る。実績のない担当者も含める。</summary>
    /// <param name="assignees">プロジェクトの全担当者（表示順）。</param>
    /// <param name="workLogs">プロジェクトの全実績ログ。担当者未割り当ての実績は集計対象外。</param>
    /// <returns>担当者の並び順どおりの行の一覧。</returns>
    internal static List<WorkloadCalendarRow> BuildRowsByAssignee(List<Assignee> assignees, List<WorkLog> workLogs)
    {
        var logsByAssignee = workLogs.ToLookup(w => w.AssigneeId);
        return assignees
            .Select(a => new WorkloadCalendarRow(a.Id, a.Name, SumMinutesByDate(logsByAssignee[a.Id])))
            .ToList();
    }

    /// <summary>
    /// 同じ名前の担当者を同一人物とみなし、1人につき1行にまとめて実績を合算する。実績のない担当者も含める。
    /// </summary>
    /// <param name="assignees">対象プロジェクトすべての担当者。</param>
    /// <param name="workLogs">対象プロジェクトすべての実績ログ。担当者未割り当ての実績は集計対象外。</param>
    /// <returns>担当者名順の行の一覧。</returns>
    internal static List<WorkloadCalendarRow> BuildRowsByName(List<Assignee> assignees, List<WorkLog> workLogs)
    {
        var logsByAssignee = workLogs.ToLookup(w => w.AssigneeId);
        return assignees
            .GroupBy(a => a.Name)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new WorkloadCalendarRow(g.Key, g.Key, SumMinutesByDate(g.SelectMany(a => logsByAssignee[a.Id]))))
            .ToList();
    }

    /// <summary>日付ごとに実績（分）を合計する。</summary>
    /// <param name="workLogs">1人分の実績ログ。</param>
    /// <returns>日付をキーとした分合計の辞書。</returns>
    private static Dictionary<DateOnly, int> SumMinutesByDate(IEnumerable<WorkLog> workLogs)
        => workLogs.GroupBy(w => w.Date).ToDictionary(g => g.Key, g => g.Sum(w => w.Minutes));
}
