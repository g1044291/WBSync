using WBSync.Models;

namespace WBSync.Helpers;

/// <summary>タスクの日程をずらしたときの日付を、DB に触れずに計算するユーティリティ。</summary>
internal static class ScheduleShiftHelper
{
    /// <summary>
    /// タスクを指定日数だけ動かした後の開始日・終了日を計算する。
    /// 開始日が休日に当たる場合は、動かした方向の直近の稼働日にそろえる。
    /// 終了日は、元の期間に含まれる稼働日数を保つように求める（稼働日を含まない期間の場合は暦日の日数を保つ）。
    /// </summary>
    /// <param name="task">対象タスク（移動前の開始日・終了日を持つこと）。</param>
    /// <param name="deltaDays">移動日数（後ろが正、前が負）。</param>
    /// <param name="minStart">開始日の下限。移動前の開始日のほうが早い場合は、移動前の開始日を下限とする。</param>
    /// <param name="globalHolidays">全体休日の日付セット。</param>
    /// <param name="assigneeHolidays">担当者IDをキーとした個人休日の日付セット。</param>
    /// <returns>移動後の開始日と終了日。日付が未設定・逆転している場合は <see langword="null"/>。</returns>
    internal static (DateOnly Start, DateOnly End)? CalcMovedDates(
        WbsTask task,
        int deltaDays,
        DateOnly minStart,
        IReadOnlySet<DateOnly> globalHolidays,
        IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> assigneeHolidays)
    {
        if (task.StartDate is not { } oldStart || task.EndDate is not { } oldEnd || oldEnd < oldStart) return null;
        if (deltaDays == 0) return (oldStart, oldEnd);

        var lowerLimit = oldStart < minStart ? oldStart : minStart;
        var start = oldStart.AddDays(deltaDays);
        if (deltaDays < 0)
        {
            while (start > lowerLimit && WorkdayHelper.IsHoliday(start, globalHolidays, assigneeHolidays, task.AssigneeId))
                start = start.AddDays(-1);
        }
        if (start < lowerLimit) start = lowerLimit;
        start = WorkdayHelper.GetNextWorkday(start, globalHolidays, assigneeHolidays, task.AssigneeId);

        var workdayCount = WorkdayHelper.CountWorkdays(oldStart, oldEnd, globalHolidays, assigneeHolidays, task.AssigneeId);
        var end = workdayCount > 0
            ? WorkdayHelper.CalcEndDate(start, workdayCount, globalHolidays, assigneeHolidays, task.AssigneeId)
            : start.AddDays(oldEnd.DayNumber - oldStart.DayNumber);
        return (start, end);
    }

    /// <summary>
    /// 開始日を固定したまま、終了日を指定日数だけ動かした後の開始日・終了日を計算する。
    /// 終了日が休日に当たる場合は、動かした方向の直近の稼働日にそろえる。開始日より前にはしない。
    /// </summary>
    /// <param name="task">対象タスク（変更前の開始日・終了日を持つこと）。</param>
    /// <param name="deltaDays">終了日の移動日数（後ろが正、前が負）。</param>
    /// <param name="globalHolidays">全体休日の日付セット。</param>
    /// <param name="assigneeHolidays">担当者IDをキーとした個人休日の日付セット。</param>
    /// <returns>変更後の開始日（元のまま）と終了日。日付が未設定・逆転している場合は <see langword="null"/>。</returns>
    internal static (DateOnly Start, DateOnly End)? CalcResizedDates(
        WbsTask task,
        int deltaDays,
        IReadOnlySet<DateOnly> globalHolidays,
        IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> assigneeHolidays)
    {
        if (task.StartDate is not { } start || task.EndDate is not { } oldEnd || oldEnd < start) return null;
        if (deltaDays == 0) return (start, oldEnd);

        var end = oldEnd.AddDays(deltaDays);
        if (deltaDays > 0)
            return (start, WorkdayHelper.GetNextWorkday(end, globalHolidays, assigneeHolidays, task.AssigneeId));

        while (end > start && WorkdayHelper.IsHoliday(end, globalHolidays, assigneeHolidays, task.AssigneeId))
            end = end.AddDays(-1);
        return (start, end < start ? start : end);
    }

    /// <summary>
    /// 先行タスクの終了日が変わったときに、連鎖して変わる後続タスクの開始日・終了日を計算する。
    /// 後続タスクの開始日 = 前タスク終了日の翌稼働日。終了日は後続タスクの既存の期間（開始日〜終了日の日数）を維持したままずらす
    /// （工数からの再計算は行わない）。既存の開始日・終了日が未設定の場合のみ、工数から終了日を算出する。
    /// </summary>
    /// <param name="allTasks">プロジェクト内の全タスク。変更しない。</param>
    /// <param name="predecessorId">起点となる先行タスクのID。</param>
    /// <param name="predecessorEnd">先行タスクの新しい終了日。</param>
    /// <param name="globalHolidays">全体休日の日付セット。</param>
    /// <param name="assigneeHolidays">担当者IDをキーとした個人休日の日付セット。</param>
    /// <returns>日付が変わる後続タスクのIDと、新しい開始日・終了日。変わらないタスクは含めない。</returns>
    internal static Dictionary<int, (DateOnly Start, DateOnly? End)> CalcSuccessorDates(
        IReadOnlyCollection<WbsTask> allTasks,
        int predecessorId,
        DateOnly predecessorEnd,
        IReadOnlySet<DateOnly> globalHolidays,
        IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> assigneeHolidays)
    {
        var changes = new Dictionary<int, (DateOnly Start, DateOnly? End)>();
        var queue = new Queue<(int Id, DateOnly End)>();
        queue.Enqueue((predecessorId, predecessorEnd));

        while (queue.Count > 0)
        {
            var (currentId, currentEnd) = queue.Dequeue();
            // 先行タスクは1件までなので、循環がなければ各タスクは1回しか処理されない。循環データでは起点・処理済みで打ち切る
            foreach (var successor in allTasks.Where(t =>
                         t.PredecessorId == currentId && t.Id != predecessorId && !changes.ContainsKey(t.Id)))
            {
                var newStart = WorkdayHelper.GetNextWorkday(currentEnd.AddDays(1), globalHolidays, assigneeHolidays, successor.AssigneeId);
                var newEnd = CalcSuccessorEnd(successor, newStart, globalHolidays, assigneeHolidays);
                if (successor.StartDate == newStart && successor.EndDate == newEnd) continue;

                changes[successor.Id] = (newStart, newEnd);
                if (newEnd is { } end) queue.Enqueue((successor.Id, end));
            }
        }
        return changes;
    }

    /// <summary>後続タスクの新しい終了日を計算する。</summary>
    /// <param name="successor">後続タスク（変更前の日付を持つこと）。</param>
    /// <param name="newStart">新しい開始日。</param>
    /// <param name="globalHolidays">全体休日の日付セット。</param>
    /// <param name="assigneeHolidays">担当者IDをキーとした個人休日の日付セット。</param>
    /// <returns>新しい終了日。期間も工数も未設定の場合は <see langword="null"/>。</returns>
    private static DateOnly? CalcSuccessorEnd(
        WbsTask successor,
        DateOnly newStart,
        IReadOnlySet<DateOnly> globalHolidays,
        IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> assigneeHolidays)
    {
        // 期間（開始日〜終了日の日数）を維持したままずらす（工数からの再計算は行わない）
        if (successor.StartDate is { } oldStart && successor.EndDate is { } oldEnd)
            return newStart.AddDays(oldEnd.DayNumber - oldStart.DayNumber);

        return (successor.PlannedWorkDays ?? successor.WorkDays) is { } workDays
            ? WorkdayHelper.CalcEndDate(newStart, workDays, globalHolidays, assigneeHolidays, successor.AssigneeId)
            : null;
    }
}
