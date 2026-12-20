using Microsoft.EntityFrameworkCore;
using WBSync.Data;
using WBSync.Helpers;
using WBSync.Models;
using WBSync.Repositories.Interfaces;

namespace WBSync.Repositories;

/// <summary><see cref="IMilestoneRepository"/> の EF Core 実装。</summary>
public class MilestoneRepository(AppDbContext db) : IMilestoneRepository
{
    /// <summary>指定プロジェクトのマイルストーンを日付順（同日は登録順）で取得する。</summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <returns>マイルストーンのリスト。</returns>
    public Task<List<Milestone>> GetByProjectAsync(int projectId)
        => db.Milestones
             .AsNoTracking()
             .Where(m => m.ProjectId == projectId)
             .OrderBy(m => m.Date)
             .ThenBy(m => m.Id)
             .ToListAsync();

    /// <summary>マイルストーンを新規作成する。</summary>
    /// <param name="milestone">作成するマイルストーン。入力チェック（名前の空欄不可・前後空白の除去）は呼び出し側で行う。</param>
    /// <returns>DB に保存されたマイルストーン。</returns>
    public async Task<Milestone> CreateAsync(Milestone milestone)
    {
        var now = DateTimeHelper.Now();
        milestone.CreatedAt = now;
        milestone.UpdatedAt = now;
        db.Milestones.Add(milestone);
        try
        {
            await db.SaveChangesAsync();
            return milestone;
        }
        finally
        {
            // 一覧は AsNoTracking で取得するため、保存後も追跡し続けない
            db.Entry(milestone).State = EntityState.Detached;
        }
    }

    /// <summary>マイルストーンの名前と日付を変更する。</summary>
    /// <param name="id">マイルストーンID。</param>
    /// <param name="name">変更後の名前。入力チェックは呼び出し側で行う。</param>
    /// <param name="date">変更後の日付。</param>
    public async Task UpdateAsync(int id, string name, DateOnly date)
    {
        await db.Milestones
            .Where(m => m.Id == id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(m => m.Name, name)
                .SetProperty(m => m.Date, date)
                .SetProperty(m => m.UpdatedAt, DateTimeHelper.Now()));
    }

    /// <summary>マイルストーンを削除する。</summary>
    /// <param name="id">マイルストーンID。</param>
    public async Task DeleteAsync(int id)
    {
        await db.Milestones.Where(m => m.Id == id).ExecuteDeleteAsync();
    }
}
