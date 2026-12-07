using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WBSync.Models;

/// <summary>
/// グローバル担当者個人休日エンティティ。同一グローバル担当者内で日付は一意。
/// 稼働日判定時は、連携しているプロジェクト内担当者の個人休日と和集合として扱う。
/// </summary>
[Table("global_assignee_holidays")]
public class GlobalAssigneeHoliday
{
    /// <summary>グローバル担当者個人休日ID。</summary>
    [Column("id")]
    public int Id { get; set; }

    /// <summary>グローバル担当者ID。</summary>
    [Column("global_assignee_id")]
    public int GlobalAssigneeId { get; set; }

    /// <summary>休日の日付（yyyy-MM-dd 形式）。同一グローバル担当者内で一意。</summary>
    [Column("date")]
    [Required]
    public string Date { get; set; } = string.Empty;

    /// <summary>メモ（例：有給休暇）。省略可。</summary>
    [Column("memo")]
    public string? Memo { get; set; }

    /// <summary>所属グローバル担当者。</summary>
    public GlobalAssignee GlobalAssignee { get; set; } = null!;
}
