using System.ComponentModel.DataAnnotations.Schema;

namespace WBSync.Models;

/// <summary>タスクとタグの中間エンティティ。複合主キー（task_id, tag_id）。</summary>
[Table("task_tags")]
public class TaskTag
{
    /// <summary>タスクID。</summary>
    [Column("task_id")]
    public int TaskId { get; set; }

    /// <summary>タグID。</summary>
    [Column("tag_id")]
    public int TagId { get; set; }

    /// <summary>対象タスク。</summary>
    public WbsTask Task { get; set; } = null!;

    /// <summary>付与されたタグ。</summary>
    public Tag Tag { get; set; } = null!;
}
