namespace WBSync.Models;

/// <summary>ダッシュボードの集計カードの1行（担当者・フェーズ・タグのいずれか1つ、または合計）。</summary>
/// <param name="Name">行の見出し（担当者名・フェーズ名・タグ名・「未設定」・「合計」）。</param>
/// <param name="TotalCount">リーフタスクの件数。保留を含む。</param>
/// <param name="CompletedCount">ステータス「完了」の件数。</param>
/// <param name="InProgressCount">ステータス「進行中」の件数（仕掛）。</param>
/// <param name="NotStartedCount">ステータス「未着手」の件数。</param>
/// <param name="OnHoldCount">ステータス「保留」の件数。</param>
/// <param name="Progress">進捗率（0〜100）。対象タスクがない場合は <see langword="null"/>。</param>
/// <param name="DelayWorkDays">前倒し/遅れ（人日）。プラス＝遅れ、マイナス＝前倒し。予定工数未設定のタスクは含まない。</param>
public sealed record TaskSummaryRow(
    string Name,
    int TotalCount,
    int CompletedCount,
    int InProgressCount,
    int NotStartedCount,
    int OnHoldCount,
    double? Progress,
    double DelayWorkDays);
