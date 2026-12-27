namespace WBSync.Models;

/// <summary>ダッシュボード画面での担当者ごとの工数集計結果。</summary>
/// <param name="AssigneeId">担当者ID。「未設定」行の場合は 0。</param>
/// <param name="AssigneeName">担当者名。担当者が未設定のタスク・実績をまとめる行の場合は「未設定」。</param>
/// <param name="StartDate">この担当者の現在の担当リーフタスクの開始日の最小値。対象タスクがない、または開始日未設定の場合は <see langword="null"/>。</param>
/// <param name="EndDate">この担当者の現在の担当リーフタスクの終了日の最大値。対象タスクがない、または終了日未設定の場合は <see langword="null"/>。</param>
/// <param name="EstimateWorkDays">対象タスクの見積工数合計（人日）。集計期間指定時（期間内実績のみを集計する表示）は <see langword="null"/>。</param>
/// <param name="PlannedWorkDays">対象タスクの予定工数合計（人日）。集計期間指定時は <see langword="null"/>。</param>
/// <param name="ActualPersonDays">対象タスクの実績合計（人日）。集計期間指定時は期間内に記録された実績のみの合計。</param>
/// <param name="RemainingWorkDays">残工数（予定工数合計 − 実績合計）。集計期間指定時は <see langword="null"/>。</param>
/// <param name="RemainingEffortWorkDays">現在の担当リーフタスクの残作業工数の合計（人日）。予定工数未設定のタスクは集計対象外。集計期間指定時は <see langword="null"/>。</param>
/// <param name="DelayWorkDays">
/// 前倒し/遅れ（プラス＝遅れ、マイナス＝前倒し）。現在の担当リーフタスクのうち予定工数が設定されたタスクごとの前倒し/遅れ（<see cref="AssigneeTaskRow.DelayWorkDays"/>）の合計。
/// 予定工数未設定のタスクは集計対象外。集計期間指定時は <see langword="null"/>。
/// </param>
internal sealed record AssigneeSummary(
    int AssigneeId,
    string AssigneeName,
    DateOnly? StartDate,
    DateOnly? EndDate,
    double? EstimateWorkDays,
    double? PlannedWorkDays,
    double ActualPersonDays,
    double? RemainingWorkDays,
    double? RemainingEffortWorkDays,
    double? DelayWorkDays);
