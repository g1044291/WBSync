using Microsoft.EntityFrameworkCore;
using WBSync.Data;
using WBSync.Helpers;
using WBSync.Models;
using WBSync.Repositories.Interfaces;

namespace WBSync.Repositories;

/// <summary><see cref="ITagRepository"/> の EF Core 実装。</summary>
public class TagRepository(AppDbContext db) : ITagRepository
{
    /// <summary>指定プロジェクトのタグを名前順で取得する。</summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <returns>タグのリスト。</returns>
    public Task<List<Tag>> GetByProjectAsync(int projectId)
        => db.Tags
             .AsNoTracking()
             .Where(t => t.ProjectId == projectId)
             .OrderBy(t => t.Name)
             .ToListAsync();

    /// <summary>指定プロジェクトの全タスクに付与されたタグを、タスクIDごとに名前順で取得する。</summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <returns>タスクID をキー、付与タグ名のリストを値とする辞書。タグのないタスクは含まない。</returns>
    public async Task<Dictionary<int, List<string>>> GetTagNamesByTaskAsync(int projectId)
    {
        var rows = await db.TaskTags
            .AsNoTracking()
            .Where(tt => tt.Tag.ProjectId == projectId)
            .Select(tt => new { tt.TaskId, tt.Tag.Name })
            .ToListAsync();

        return rows
            .GroupBy(r => r.TaskId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(r => r.Name).Order(StringComparer.Ordinal).ToList());
    }

    /// <summary>
    /// タスクに付与するタグを指定した名前の集合で置き換える。
    /// プロジェクト内に存在しないタグ名は新規作成し、どのタスクにも付与されなくなったタグは削除する。
    /// </summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <param name="taskId">対象タスクID。</param>
    /// <param name="tagNames">付与するタグ名のコレクション。前後の空白は除去し、空文字・重複は無視する。</param>
    public async Task SetTaskTagsAsync(int projectId, int taskId, IEnumerable<string> tagNames)
    {
        var names = tagNames
            .Select(n => n.Trim())
            .Where(n => n.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        await using var tx = await db.Database.BeginTransactionAsync();

        var existingTags = await db.Tags
            .Where(t => t.ProjectId == projectId && names.Contains(t.Name))
            .ToListAsync();

        var now = DateTimeHelper.Now();
        var newTags = names
            .Where(n => existingTags.All(t => t.Name != n))
            .Select(n => new Tag { ProjectId = projectId, Name = n, CreatedAt = now })
            .ToList();
        db.Tags.AddRange(newTags);
        await db.SaveChangesAsync();

        var targetTagIds = existingTags.Concat(newTags).Select(t => t.Id).ToHashSet();

        await db.TaskTags
            .Where(tt => tt.TaskId == taskId && !targetTagIds.Contains(tt.TagId))
            .ExecuteDeleteAsync();

        var currentTagIds = await db.TaskTags
            .Where(tt => tt.TaskId == taskId)
            .Select(tt => tt.TagId)
            .ToListAsync();
        db.TaskTags.AddRange(targetTagIds
            .Except(currentTagIds)
            .Select(tagId => new TaskTag { TaskId = taskId, TagId = tagId }));
        await db.SaveChangesAsync();

        // どのタスクにも付与されていないタグを削除する
        await db.Tags
            .Where(t => t.ProjectId == projectId && !t.TaskTags.Any())
            .ExecuteDeleteAsync();

        await tx.CommitAsync();

        // ExecuteDelete で削除した行が追跡に残らないよう、タグ関連の追跡をすべて解除する
        foreach (var entry in db.ChangeTracker.Entries()
                     .Where(e => e.Entity is Tag or TaskTag)
                     .ToList())
            entry.State = EntityState.Detached;
    }
}
