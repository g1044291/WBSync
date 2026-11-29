using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WBSync.Models;

/// <summary>タスクに付与するタグエンティティ。プロジェクト単位で管理し、同一プロジェクト内で名前は重複しない。</summary>
[Table("tags")]
public class Tag
{
    /// <summary>タグID。</summary>
    [Column("id")]
    public int Id { get; set; }

    /// <summary>所属プロジェクトID。</summary>
    [Column("project_id")]
    public int ProjectId { get; set; }

    /// <summary>タグ名。</summary>
    [Column("name")]
    [Required]
    public string Name { get; set; } = string.Empty;

    /// <summary>作成日時（yyyy-MM-dd HH:mm:ss 形式）。</summary>
    [Column("created_at")]
    public string CreatedAt { get; set; } = string.Empty;

    /// <summary>所属プロジェクト。</summary>
    public Project Project { get; set; } = null!;

    /// <summary>このタグを付与しているタスクとの関連コレクション。</summary>
    public ICollection<TaskTag> TaskTags { get; set; } = [];
}
