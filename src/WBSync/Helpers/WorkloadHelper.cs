using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Helpers;

/// <summary>
/// 担当者の日ごとの割り当て（負荷）と、予定の重複・期限超過を求めるユーティリティ。
/// 1タスクにつき、開始日から工数（予定工数、未設定なら見積工数）分の稼働日に1日1人日を割り当てるものとして数える。
/// 担当者・開始日・工数のいずれかが未設定のタスクは対象外とする。
/// </summary>
internal static class WorkloadHelper
{
    /// <summary>「担当者の負荷」で集計する稼働日数。</summary>
    internal const int LoadWindowWorkdays = 10;

    /// <summary>タスクごとの稼働日を求める。</summary>
    /// <param name="tasks">対象タスク。</param>
    /// <param name="globalHolidays">全体休日の日付セット。</param>
    /// <param name="assigneeHolidays">担当者IDをキーとした個人休日の日付セット。</param>
    /// <returns>負荷の対象になるタスクと、その稼働日。</returns>
    internal static List<TaskAllocation> BuildAllocations(
        IEnumerable<WbsTask> tasks,
        IReadOnlySet<DateOnly> globalHolidays,
        IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> assigneeHolidays)
    {
        var allocations = new List<TaskAllocation>();
        foreach (var task in tasks)
        {
            if (task.AssigneeId is not { } assigneeId) continue;
            if (task.StartDate is not { } start) continue;
            if ((task.PlannedWorkDays ?? task.WorkDays) is not { } workDays) continue;

            var days = WorkdayHelper.GetWorkdays(start, workDays, globalHolidays, assigneeHolidays, assigneeId).ToList();
            if (days.Count > 0) allocations.Add(new TaskAllocation(task, assigneeId, days));
        }
        return allocations;
    }

    /// <summary>担当者・日付ごとのタスク件数を数える。</summary>
    /// <param name="allocations">タスクごとの稼働日。</param>
    /// <returns>担当者IDと日付をキーとしたタスク件数。</returns>
    internal static Dictionary<(int AssigneeId, DateOnly Date), int> CountByDay(IEnumerable<TaskAllocation> allocations)
        => allocations
            .SelectMany(a => a.Days.Select(d => (a.AssigneeId, Date: d)))
            .GroupBy(key => key)
            .ToDictionary(g => g.Key, g => g.Count());

    /// <summary>同一担当者の別タスクと稼働日が重複しているタスクと、その日数を求める。</summary>
    /// <param name="allocations">タスクごとの稼働日。</param>
    /// <param name="counts"><see cref="CountByDay"/> の結果。</param>
    /// <returns>重複のあるタスクのIDと重複日数。</returns>
    internal static Dictionary<int, int> BuildOverlapDays(
        IEnumerable<TaskAllocation> allocations,
        IReadOnlyDictionary<(int AssigneeId, DateOnly Date), int> counts)
        => allocations
            .Select(a => (a.Task.Id, Days: a.Days.Count(d => counts[(a.AssigneeId, d)] > 1)))
            .Where(x => x.Days > 0)
            .ToDictionary(x => x.Id, x => x.Days);

    /// <summary>終了日を過ぎても完了していないタスクの超過日数（暦日）を返す。</summary>
    /// <param name="task">対象のリーフタスク。</param>
    /// <param name="today">今日の日付。</param>
    /// <returns>超過日数。完了済み・終了日未設定・期限内の場合は 0。</returns>
    internal static int GetOverdueDays(WbsTask task, DateOnly today)
        => task.Status != WbsTaskStatus.Completed && task.EndDate is { } end && end < today
            ? today.DayNumber - end.DayNumber
            : 0;

    /// <summary>「日ごとの負荷」に表示する、チャート列ごとの積み上げを構築する。</summary>
    /// <param name="columns">日スケールのチャート列一覧。</param>
    /// <param name="counts"><see cref="CountByDay"/> の結果。</param>
    /// <param name="colors">担当者の表示色（この順番で下から積む）。</param>
    /// <returns>チャート列と同じ並びの積み上げ。</returns>
    internal static List<DailyLoad> BuildDailyLoads(
        IEnumerable<ChartColumn> columns,
        IReadOnlyDictionary<(int AssigneeId, DateOnly Date), int> counts,
        IReadOnlyList<AssigneeColor> colors)
        => columns.Select(col =>
        {
            var assigned = colors
                .Where(c => c.AssigneeId is not null)
                .Select(c => (Color: c, Count: counts.GetValueOrDefault((c.AssigneeId!.Value, col.Date))))
                .Where(x => x.Count > 0)
                .ToList();
            // 1人1日1人日までを下に積み、超えた分を上にまとめる
            var segments = assigned.Select(x => new DailyLoadSegment(x.Color.Color, false))
                .Concat(assigned.SelectMany(x => Enumerable.Repeat(new DailyLoadSegment(x.Color.Color, true), x.Count - 1)))
                .ToList();
            var tooltip = segments.Count == 0
                ? string.Empty
                : $"{col.Date:M/d} " + string.Join("、", assigned.Select(x => $"{x.Color.Name} {x.Count}人日"));
            return new DailyLoad(col.Date, segments, tooltip);
        }).ToList();

    /// <summary>今日以降の <see cref="LoadWindowWorkdays"/> 稼働日（土日・全体休日を除く）を返す。</summary>
    /// <param name="today">今日の日付。</param>
    /// <param name="globalHolidays">全体休日の日付セット。</param>
    /// <returns>集計対象の日付（昇順）。</returns>
    internal static List<DateOnly> BuildLoadWindow(DateOnly today, IReadOnlySet<DateOnly> globalHolidays)
    {
        var noPersonalHolidays = new Dictionary<int, IReadOnlySet<DateOnly>>();
        var start = WorkdayHelper.GetNextWorkday(today, globalHolidays, noPersonalHolidays);
        return WorkdayHelper.GetWorkdays(start, LoadWindowWorkdays, globalHolidays, noPersonalHolidays).ToList();
    }

    /// <summary>「担当者の負荷」に表示する、担当者ごとの割り当て状況を求める。</summary>
    /// <param name="window">集計対象の日付。</param>
    /// <param name="counts"><see cref="CountByDay"/> の結果。</param>
    /// <param name="colors">担当者の表示色（表示順）。</param>
    /// <param name="assigneeHolidays">担当者IDをキーとした個人休日の日付セット。</param>
    /// <returns>担当者ごとの割り当て状況。</returns>
    internal static List<AssigneeLoad> BuildAssigneeLoads(
        IReadOnlyList<DateOnly> window,
        IReadOnlyDictionary<(int AssigneeId, DateOnly Date), int> counts,
        IEnumerable<AssigneeColor> colors,
        IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> assigneeHolidays)
        => colors
            .Where(c => c.AssigneeId is not null)
            .Select(c =>
            {
                var id = c.AssigneeId!.Value;
                var workdays = window.Where(d => !assigneeHolidays.TryGetValue(id, out var h) || !h.Contains(d)).ToList();
                var daily = workdays.Select(d => counts.GetValueOrDefault((id, d))).ToList();
                return new AssigneeLoad(c.Name, c.Color, daily.Sum(), workdays.Count, daily.Count(n => n > 1), daily.Count(n => n == 0));
            })
            .ToList();

    /// <summary>
    /// 「要対応」に表示する一覧を作成する。期限超過のタスク（超過日数の多い順）、今日以降に予定が重複する担当者の順に並べる。
    /// </summary>
    /// <param name="leafTasks">プロジェクト内のリーフタスク。</param>
    /// <param name="allocations">タスクごとの稼働日。</param>
    /// <param name="counts"><see cref="CountByDay"/> の結果。</param>
    /// <param name="colors">担当者の表示色（表示順）。</param>
    /// <param name="today">今日の日付。</param>
    /// <returns>要対応の一覧。</returns>
    internal static List<GanttAlert> BuildAlerts(
        IEnumerable<WbsTask> leafTasks,
        IReadOnlyCollection<TaskAllocation> allocations,
        IReadOnlyDictionary<(int AssigneeId, DateOnly Date), int> counts,
        IReadOnlyList<AssigneeColor> colors,
        DateOnly today)
    {
        var names = colors.Where(c => c.AssigneeId is not null).ToDictionary(c => c.AssigneeId!.Value, c => c.Name);
        var alerts = leafTasks
            .Select(t => (Task: t, Days: GetOverdueDays(t, today)))
            .Where(x => x.Days > 0)
            .OrderByDescending(x => x.Days)
            .Select(x => new GanttAlert(
                x.Task.Name,
                $"期限を{x.Days}日超過・進捗{x.Task.Progress}%"
                + (x.Task.AssigneeId is { } id && names.TryGetValue(id, out var name) ? $"・{name}" : "")))
            .ToList();

        foreach (var (assigneeId, name) in names)
        {
            var days = counts
                .Where(c => c.Key.AssigneeId == assigneeId && c.Value > 1 && c.Key.Date >= today)
                .Select(c => c.Key.Date)
                .Order()
                .ToList();
            if (days.Count == 0) continue;

            var taskNames = allocations
                .Where(a => a.AssigneeId == assigneeId && a.Days.Any(days.Contains))
                .Select(a => a.Task.Name);
            alerts.Add(new GanttAlert(
                $"{name}の予定が{days.Count}日重複",
                $"{days[0]:M/d}〜・{string.Join("、", taskNames)}"));
        }
        return alerts;
    }
}
