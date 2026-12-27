using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Helpers;

/// <summary>残作業工数（予定工数と進捗率から求める、残りの作業量）の算出に関するユーティリティ。</summary>
internal static class RemainingEffortHelper
{
    /// <summary>リーフタスク1件の残作業工数を、予定工数 × (1 − 進捗率 / 100) で算出する。</summary>
    /// <param name="plannedWorkDays">予定工数（人日）。未設定の場合は <see langword="null"/>。</param>
    /// <param name="progress">進捗率（0〜100）。</param>
    /// <param name="status">ステータス。「完了」の場合は進捗率によらず 0 とする。</param>
    /// <returns>残作業工数（人日）。予定工数が未設定の場合は <see langword="null"/>（算出不可）。</returns>
    internal static double? Calc(double? plannedWorkDays, int progress, WbsTaskStatus status)
    {
        if (!plannedWorkDays.HasValue) return null;
        return status == WbsTaskStatus.Completed ? 0 : plannedWorkDays.Value * (100 - progress) / 100;
    }

    /// <summary>リーフタスク1件の残作業工数を算出する。</summary>
    /// <param name="task">対象のリーフタスク。</param>
    /// <returns>残作業工数（人日）。予定工数が未設定の場合は <see langword="null"/>（算出不可）。</returns>
    internal static double? Calc(WbsTask task) => Calc(task.PlannedWorkDays, task.Progress, task.Status);

    /// <summary>残作業工数を合計する。算出不可（<see langword="null"/>）の値は対象に含めない。</summary>
    /// <param name="values">合計する残作業工数（人日）。</param>
    /// <returns>合計値（人日）。算出可能な値が1つもない場合は <see langword="null"/>。</returns>
    internal static double? Sum(IEnumerable<double?> values)
        => values.Aggregate((double?)null, (sum, value) => value.HasValue ? (sum ?? 0) + value.Value : sum);
}
