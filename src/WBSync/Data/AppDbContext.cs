using Microsoft.EntityFrameworkCore;
using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Data;

/// <summary>アプリケーションの EF Core データベースコンテキスト。</summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    /// <summary>プロジェクトテーブル。</summary>
    public DbSet<Project> Projects => Set<Project>();

    /// <summary>担当者テーブル。</summary>
    public DbSet<Assignee> Assignees => Set<Assignee>();

    /// <summary>タスクテーブル。</summary>
    public DbSet<WbsTask> Tasks => Set<WbsTask>();

    /// <summary>グローバル担当者マスタテーブル。</summary>
    public DbSet<GlobalAssignee> GlobalAssignees => Set<GlobalAssignee>();

    /// <summary>全体休日テーブル。</summary>
    public DbSet<GlobalHoliday> GlobalHolidays => Set<GlobalHoliday>();

    /// <summary>担当者個人休日テーブル。</summary>
    public DbSet<AssigneeHoliday> AssigneeHolidays => Set<AssigneeHoliday>();

    /// <summary>グローバル担当者個人休日テーブル。</summary>
    public DbSet<GlobalAssigneeHoliday> GlobalAssigneeHolidays => Set<GlobalAssigneeHoliday>();

    /// <summary>日々の作業実績テーブル。</summary>
    public DbSet<WorkLog> WorkLogs => Set<WorkLog>();

    /// <summary>タグテーブル。</summary>
    public DbSet<Tag> Tags => Set<Tag>();

    /// <summary>タスクとタグの中間テーブル。</summary>
    public DbSet<TaskTag> TaskTags => Set<TaskTag>();

    /// <summary>マイルストーンテーブル。</summary>
    public DbSet<Milestone> Milestones => Set<Milestone>();

    /// <summary>
    /// 型ごとの既定の値変換を設定する。
    /// DB の保存形式は従来どおり日付 <c>yyyy-MM-dd</c>、日時 <c>yyyy-MM-dd HH:mm:ss</c> の TEXT に固定する。
    /// </summary>
    /// <param name="configurationBuilder">モデル構成の規約ビルダー。</param>
    /// <remarks>
    /// 日付は文字列比較で大小・範囲検索ができるよう、ゼロ埋めの <c>yyyy-MM-dd</c> 形式で保存する。
    /// 日時は既定の変換だと秒未満が付加されるため、秒単位に揃えて保存する。
    /// </remarks>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<DateOnly>().HaveConversion<DbDateOnlyConverter>();
        configurationBuilder.Properties<DateTime>().HaveConversion<DbDateTimeConverter>();
    }

    /// <summary>OnModelCreating でエンティティごとのマッピングを構成する。</summary>
    /// <param name="modelBuilder">モデルビルダー。</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Project>(entity =>
        {
            // DB には従来どおり日本語文字列で保存する
            entity.Property(e => e.Status)
                  .HasConversion(
                      v => v.ToDisplayName(),
                      v => ProjectStatusExtensions.FromDisplayName(v))
                  .HasDefaultValue(ProjectStatus.NotStarted);
            entity.ToTable(t => t.HasCheckConstraint(
                "CK_projects_status",
                $"status IN ({ToSqlInList(Enum.GetValues<ProjectStatus>().Select(s => s.ToDisplayName()))})"));

            entity.Property(e => e.CreatedAt)
                  .HasDefaultValueSql("DATETIME('now', 'localtime')");
            entity.Property(e => e.UpdatedAt)
                  .HasDefaultValueSql("DATETIME('now', 'localtime')");
        });

        modelBuilder.Entity<GlobalAssignee>(entity =>
        {
            entity.HasIndex(e => e.Name)
                  .IsUnique()
                  .HasDatabaseName("idx_global_assignees_name");
        });

        modelBuilder.Entity<Assignee>(entity =>
        {
            entity.HasOne(e => e.Project)
                  .WithMany(p => p.Assignees)
                  .HasForeignKey(e => e.ProjectId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.GlobalAssignee)
                  .WithMany(g => g.ProjectAssignees)
                  .HasForeignKey(e => e.GlobalAssigneeId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.Property(e => e.CreatedAt)
                  .HasDefaultValueSql("DATETIME('now', 'localtime')");
            entity.Property(e => e.UpdatedAt)
                  .HasDefaultValueSql("DATETIME('now', 'localtime')");
        });

        modelBuilder.Entity<WbsTask>(entity =>
        {
            entity.HasOne(e => e.Project)
                  .WithMany(p => p.Tasks)
                  .HasForeignKey(e => e.ProjectId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Parent)
                  .WithMany(t => t.Children)
                  .HasForeignKey(e => e.ParentId)
                  .OnDelete(DeleteBehavior.Cascade);

            // predecessor は自己参照（Cascade 不可のため Restrict → SET NULL はマイグレーションで設定）
            entity.HasOne(e => e.Predecessor)
                  .WithMany()
                  .HasForeignKey(e => e.PredecessorId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(e => e.Assignee)
                  .WithMany(a => a.Tasks)
                  .HasForeignKey(e => e.AssigneeId)
                  .OnDelete(DeleteBehavior.SetNull);

            // DB には従来どおり日本語文字列で保存する
            entity.Property(e => e.Status)
                  .HasConversion(
                      v => v.ToDisplayName(),
                      v => WbsTaskStatusExtensions.FromDisplayName(v))
                  .HasDefaultValue(WbsTaskStatus.NotStarted);
            entity.ToTable(t => t.HasCheckConstraint(
                "CK_tasks_status",
                $"status IN ({ToSqlInList(Enum.GetValues<WbsTaskStatus>().Select(s => s.ToDisplayName()))})"));

            entity.Property(e => e.Progress)
                  .HasDefaultValue(0);
            entity.ToTable(t => t.HasCheckConstraint(
                "CK_tasks_progress",
                "progress >= 0 AND progress <= 100"));

            entity.Property(e => e.CreatedAt)
                  .HasDefaultValueSql("DATETIME('now', 'localtime')");
            entity.Property(e => e.UpdatedAt)
                  .HasDefaultValueSql("DATETIME('now', 'localtime')");

            entity.HasIndex(e => e.ProjectId).HasDatabaseName("idx_tasks_project_id");
            entity.HasIndex(e => e.ParentId).HasDatabaseName("idx_tasks_parent_id");
            entity.HasIndex(e => e.PredecessorId).HasDatabaseName("idx_tasks_predecessor_id");
        });

        modelBuilder.Entity<GlobalHoliday>(entity =>
        {
            entity.HasIndex(e => e.Date)
                  .IsUnique()
                  .HasDatabaseName("idx_global_holidays_date");
        });

        modelBuilder.Entity<AssigneeHoliday>(entity =>
        {
            entity.HasOne(e => e.Assignee)
                  .WithMany(a => a.Holidays)
                  .HasForeignKey(e => e.AssigneeId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.AssigneeId, e.Date })
                  .IsUnique()
                  .HasDatabaseName("idx_assignee_holidays_assignee_date");

            entity.HasIndex(e => e.AssigneeId)
                  .HasDatabaseName("idx_assignee_holidays_assignee_id");
        });

        modelBuilder.Entity<GlobalAssigneeHoliday>(entity =>
        {
            entity.HasOne(e => e.GlobalAssignee)
                  .WithMany(g => g.Holidays)
                  .HasForeignKey(e => e.GlobalAssigneeId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.GlobalAssigneeId, e.Date })
                  .IsUnique()
                  .HasDatabaseName("idx_global_assignee_holidays_global_assignee_date");
        });

        modelBuilder.Entity<WorkLog>(entity =>
        {
            entity.HasOne(e => e.Task)
                  .WithMany(t => t.WorkLogs)
                  .HasForeignKey(e => e.TaskId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Assignee)
                  .WithMany(a => a.WorkLogs)
                  .HasForeignKey(e => e.AssigneeId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(e => e.TaskId)
                  .HasDatabaseName("idx_work_logs_task_id");

            entity.HasIndex(e => e.AssigneeId)
                  .HasDatabaseName("idx_work_logs_assignee_id");
        });

        modelBuilder.Entity<Tag>(entity =>
        {
            entity.HasOne(e => e.Project)
                  .WithMany(p => p.Tags)
                  .HasForeignKey(e => e.ProjectId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.Property(e => e.CreatedAt)
                  .HasDefaultValueSql("DATETIME('now', 'localtime')");

            entity.HasIndex(e => new { e.ProjectId, e.Name })
                  .IsUnique()
                  .HasDatabaseName("idx_tags_project_name");
        });

        modelBuilder.Entity<TaskTag>(entity =>
        {
            entity.HasKey(e => new { e.TaskId, e.TagId });

            entity.HasOne(e => e.Task)
                  .WithMany(t => t.TaskTags)
                  .HasForeignKey(e => e.TaskId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Tag)
                  .WithMany(t => t.TaskTags)
                  .HasForeignKey(e => e.TagId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.TagId)
                  .HasDatabaseName("idx_task_tags_tag_id");
        });

        modelBuilder.Entity<Milestone>(entity =>
        {
            entity.HasOne(e => e.Project)
                  .WithMany(p => p.Milestones)
                  .HasForeignKey(e => e.ProjectId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.Property(e => e.CreatedAt)
                  .HasDefaultValueSql("DATETIME('now', 'localtime')");
            entity.Property(e => e.UpdatedAt)
                  .HasDefaultValueSql("DATETIME('now', 'localtime')");

            entity.HasIndex(e => e.ProjectId)
                  .HasDatabaseName("idx_milestones_project_id");
        });
    }

    /// <summary>文字列の並びを SQL の IN 句用リスト（例: <c>'a', 'b'</c>）に整形する。</summary>
    /// <param name="values">リストに含める文字列。</param>
    /// <returns>シングルクォートで囲みカンマ区切りにした文字列。</returns>
    private static string ToSqlInList(IEnumerable<string> values) =>
        string.Join(", ", values.Select(v => $"'{v}'"));
}
