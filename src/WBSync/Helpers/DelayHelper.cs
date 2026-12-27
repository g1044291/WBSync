using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Helpers;

/// <summary>工数ベースの前倒し/遅れ（プラス＝遅れ、マイナス＝前倒し）の判定・表示に関するユーティリティ。</summary>
internal static class DelayHelper
{
    /// <summary>
    /// リーフタスク1件の前倒し/遅れ工数（実績 − 予定工数）に判定条件を適用して算出する。
    /// プラス（実績が予定工数を超過＝遅れ）は常にそのまま、マイナス（前倒し）はステータスが「完了」の場合のみそのまま、
    /// それ以外は 0 とする。
    /// </summary>
    /// <param name="task">対象のリーフタスク。</param>
    /// <param name="actualPersonDays">タスクの実績合計（人日）。</param>
    /// <returns>判定条件適用後の前倒し/遅れ工数（人日）。予定工数が未設定の場合は <see langword="null"/>（算出不可）。</returns>
    internal static double? CalcDelayWorkDays(WbsTask task, double actualPersonDays)
    {
        if (!task.PlannedWorkDays.HasValue) return null;

        var diff = actualPersonDays - task.PlannedWorkDays.Value;
        if (diff > 0) return diff;
        return task.Status == WbsTaskStatus.Completed ? diff : 0;
    }

    /// <summary>ダッシュボードの前倒し/遅れの文字色用 CSS クラスを返す。</summary>
    /// <param name="delayWorkDays">前倒し/遅れ（人日）。算出不可の場合は <see langword="null"/>。</param>
    /// <returns>遅れ（プラス）は <c>value-delayed</c>（赤）、前倒し（マイナス）は <c>value-ahead</c>（緑）、それ以外は空文字。</returns>
    internal static string GetCssClass(double? delayWorkDays) => delayWorkDays switch
    {
        > 0 => "value-delayed",
        < 0 => "value-ahead",
        _ => string.Empty
    };
}
