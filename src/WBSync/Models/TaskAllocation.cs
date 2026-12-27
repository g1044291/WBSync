namespace WBSync.Models;

/// <summary>担当者の負荷を数えるための、タスク1件の割り当て（1日につき1人日）。</summary>
/// <param name="Task">対象タスク。</param>
/// <param name="AssigneeId">担当者ID。</param>
/// <param name="Days">割り当てられた稼働日（昇順）。</param>
internal sealed record TaskAllocation(WbsTask Task, int AssigneeId, IReadOnlyList<DateOnly> Days);
