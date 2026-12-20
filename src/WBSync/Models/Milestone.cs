using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WBSync.Models;

/// <summary>
/// マイルストーンエンティティ。リリース日・レビュー日など、期間を持たない節目の日付をプロジェクト単位で管理する。
/// タスクとの依存関係は持たず、スケジュール再計算には影響しない。
/// </summary>
[Table("milestones")]
public class Milestone
{
    /// <summary>マイルストーンID。</summary>
    [Column("id")]
    public int Id { get; set; }

    /// <summary>所属プロジェクトID。</summary>
    [Column("project_id")]
    public int ProjectId { get; set; }

    /// <summary>マイルストーン名。</summary>
    [Column("name")]
    [Required]
    public string Name { get; set; } = string.Empty;

    /// <summary>マイルストーンの日付。</summary>
    [Column("date")]
    [Required]
    public DateOnly Date { get; set; }

    /// <summary>作成日時。</summary>
    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    /// <summary>更新日時。</summary>
    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; }

    /// <summary>所属プロジェクト。</summary>
    public Project Project { get; set; } = null!;
}
