using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using WBSync.Enums;

namespace WBSync.Models;

/// <summary>プロジェクトエンティティ。</summary>
[Table("projects")]
public class Project
{
    /// <summary>プロジェクトID。</summary>
    [Column("id")]
    public int Id { get; set; }

    /// <summary>プロジェクト名。</summary>
    [Column("name")]
    [Required]
    public string Name { get; set; } = string.Empty;

    /// <summary>プロジェクト開始日。</summary>
    [Column("start_date")]
    [Required]
    public DateOnly StartDate { get; set; }

    /// <summary>ステータス。DB には日本語文字列（未着手 / 進行中 / 完了）で保存する。表示上の分類のみに使い、操作制限は行わない。</summary>
    [Column("status")]
    [Required]
    public ProjectStatus Status { get; set; } = ProjectStatus.NotStarted;

    /// <summary>完了日時。完了以外のステータスでは <see langword="null"/>。</summary>
    [Column("completed_at")]
    public DateTime? CompletedAt { get; set; }

    /// <summary>作成日時。</summary>
    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    /// <summary>更新日時。</summary>
    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; }

    /// <summary>このプロジェクトに属する担当者のコレクション。</summary>
    public ICollection<Assignee> Assignees { get; set; } = [];

    /// <summary>このプロジェクトに属するタスクのコレクション。</summary>
    public ICollection<WbsTask> Tasks { get; set; } = [];

    /// <summary>このプロジェクトに属するタグのコレクション。</summary>
    public ICollection<Tag> Tags { get; set; } = [];

    /// <summary>このプロジェクトに属するマイルストーンのコレクション。</summary>
    public ICollection<Milestone> Milestones { get; set; } = [];
}
