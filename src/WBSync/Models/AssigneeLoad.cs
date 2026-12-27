namespace WBSync.Models;

/// <summary>ガントチャート画面の「担当者の負荷」に表示する、担当者1人分の直近の割り当て状況。</summary>
/// <param name="Name">担当者名。</param>
/// <param name="Color">担当者の表示色（CSS のカラー値）。</param>
/// <param name="AssignedDays">対象期間に割り当てられた人日。</param>
/// <param name="AvailableDays">対象期間の担当者の稼働日数（個人休日を除く）。</param>
/// <param name="OverlapDays">対象期間のうち、2件以上のタスクが重なっている日数。</param>
/// <param name="FreeDays">対象期間のうち、割り当てのない稼働日数。</param>
public sealed record AssigneeLoad(
    string Name, string Color, int AssignedDays, int AvailableDays, int OverlapDays, int FreeDays);
