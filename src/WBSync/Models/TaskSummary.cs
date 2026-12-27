namespace WBSync.Models;

/// <summary>ダッシュボードの集計カード1枚分の集計結果。</summary>
/// <param name="Rows">行の一覧（表示順）。対象タスクがない場合は空。</param>
/// <param name="Total">合計行。複数の行に数えられたタスクも1回だけ数える。</param>
public sealed record TaskSummary(IReadOnlyList<TaskSummaryRow> Rows, TaskSummaryRow Total);
