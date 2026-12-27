using WBSync.Helpers;
using WBSync.Models;
using WBSync.Repositories.Interfaces;
using WBSync.Services.Interfaces;

namespace WBSync.Services;

/// <summary><see cref="IScheduleService"/> の実装。</summary>
public class ScheduleService(
    IGlobalHolidayRepository globalHolidayRepo,
    IAssigneeHolidayRepository assigneeHolidayRepo,
    ITaskRepository taskRepo) : IScheduleService
{
    /// <summary>
    /// 先行タスクの終了日から開始日・終了日を計算する。
    /// 開始日 = 先行タスク終了日の翌稼働日（当該タスクの担当者の休日で判定）。
    /// 終了日 = 工数が設定されている場合のみ算出。
    /// </summary>
    /// <param name="predecessorEndDate">先行タスクの終了日。</param>
    /// <param name="workDays">当該タスクの工数（人日）。<see langword="null"/> の場合は終了日を計算しない。</param>
    /// <param name="assigneeId">当該タスクの担当者ID。<see langword="null"/> の場合は個人休日を考慮しない。</param>
    /// <returns>計算された開始日と終了日（工数なしの場合は終了日が <see langword="null"/>）。</returns>
    public async Task<(DateOnly StartDate, DateOnly? EndDate)> CalcDatesFromPredecessorAsync(
        DateOnly predecessorEndDate,
        double? workDays,
        int? assigneeId)
    {
        var (globalHolidays, assigneeHolidays) = await LoadHolidaysAsync(assigneeId);
        var startDate = WorkdayHelper.GetNextWorkday(predecessorEndDate.AddDays(1), globalHolidays, assigneeHolidays, assigneeId);
        DateOnly? endDate = workDays.HasValue
            ? WorkdayHelper.CalcEndDate(startDate, workDays.Value, globalHolidays, assigneeHolidays, assigneeId)
            : null;

        return (startDate, endDate);
    }

    /// <summary>
    /// 開始日と工数から終了日を計算する。
    /// </summary>
    /// <param name="startDate">開始日。</param>
    /// <param name="workDays">工数（人日）。</param>
    /// <param name="assigneeId">担当者ID。<see langword="null"/> の場合は個人休日を考慮しない。</param>
    /// <returns>計算された終了日。</returns>
    public async Task<DateOnly> CalcEndDateAsync(DateOnly startDate, double workDays, int? assigneeId)
    {
        var (globalHolidays, assigneeHolidays) = await LoadHolidaysAsync(assigneeId);
        return WorkdayHelper.CalcEndDate(startDate, workDays, globalHolidays, assigneeHolidays, assigneeId);
    }

    /// <summary>
    /// 保存されたタスクの後続タスクに開始日・終了日の変更を連鎖伝播させ DB を更新する。
    /// 後続タスクの開始日 = 前タスク終了日の翌稼働日。終了日は後続タスクの既存の期間（開始日〜終了日の日数）を維持したままずらす
    /// （工数からの再計算は行わない）。既存の開始日・終了日が未設定の場合のみ、工数から終了日を算出する。
    /// 後続タスクの計算には保存されたタスクの終了日のみを使用するため、保存前後で終了日が変わっていない場合は、
    /// 開始日のみの変更であっても伝播処理自体を行わない。
    /// </summary>
    /// <param name="projectId">対象プロジェクトID。</param>
    /// <param name="savedTask">保存されたタスク（最新の EndDate を持つこと）。</param>
    /// <param name="oldEndDate">保存前の終了日。新規作成の場合は <see langword="null"/>。</param>
    public async Task PropagateSuccessorsAsync(int projectId, WbsTask savedTask, DateOnly? oldEndDate)
    {
        if (oldEndDate == savedTask.EndDate) return;
        if (!savedTask.EndDate.HasValue) return;

        var allTasks = await taskRepo.GetByProjectAsync(projectId);
        var (globalHolidays, assigneeHolidays) = await LoadHolidaysForProjectAsync(allTasks);

        var changes = ScheduleShiftHelper.CalcSuccessorDates(
            allTasks, savedTask.Id, savedTask.EndDate.Value, globalHolidays, assigneeHolidays);
        foreach (var task in allTasks)
        {
            if (!changes.TryGetValue(task.Id, out var dates)) continue;
            task.StartDate = dates.Start;
            task.EndDate = dates.End;
            await taskRepo.UpdateAsync(task);
        }
    }

    /// <summary>単一担当者の休日のみを含む休日データを DB から読み込む。</summary>
    /// <param name="assigneeId">個人休日を読み込む担当者ID。<see langword="null"/> の場合は個人休日を読み込まない。</param>
    /// <returns>全体休日のセットと、担当者IDをキーとした個人休日のセット。</returns>
    private async Task<(HashSet<DateOnly> GlobalHolidays, Dictionary<int, IReadOnlySet<DateOnly>> AssigneeHolidays)> LoadHolidaysAsync(int? assigneeId)
    {
        var globalSet = await LoadGlobalHolidaysAsync();

        var assigneeDict = new Dictionary<int, IReadOnlySet<DateOnly>>();
        if (assigneeId.HasValue)
        {
            var ah = await assigneeHolidayRepo.GetEffectiveDatesByAssigneeAsync(assigneeId.Value);
            assigneeDict[assigneeId.Value] = ah.ToHashSet();
        }

        return (globalSet, assigneeDict);
    }

    /// <summary>プロジェクト全担当者の休日を含む休日データを DB から読み込む。</summary>
    /// <param name="allTasks">担当者IDを収集する対象のタスク一覧。</param>
    /// <returns>全体休日のセットと、担当者IDをキーとした個人休日のセット。</returns>
    private async Task<(HashSet<DateOnly> GlobalHolidays, Dictionary<int, IReadOnlySet<DateOnly>> AssigneeHolidays)> LoadHolidaysForProjectAsync(List<WbsTask> allTasks)
    {
        var globalSet = await LoadGlobalHolidaysAsync();

        var assigneeIds = allTasks
            .Where(t => t.AssigneeId.HasValue)
            .Select(t => t.AssigneeId!.Value)
            .Distinct();

        var assigneeDict = new Dictionary<int, IReadOnlySet<DateOnly>>();
        foreach (var assigneeId in assigneeIds)
        {
            var ah = await assigneeHolidayRepo.GetEffectiveDatesByAssigneeAsync(assigneeId);
            assigneeDict[assigneeId] = ah.ToHashSet();
        }

        return (globalSet, assigneeDict);
    }

    /// <summary>全体休日を DB から読み込んで日付のセットにする。</summary>
    /// <returns>全体休日の日付セット。</returns>
    private async Task<HashSet<DateOnly>> LoadGlobalHolidaysAsync()
    {
        var holidays = await globalHolidayRepo.GetAllAsync();
        return holidays.Select(h => h.Date).ToHashSet();
    }
}
