using Microsoft.EntityFrameworkCore;
using WBSync.Data;
using WBSync.Models;
using WBSync.Repositories.Interfaces;

namespace WBSync.Repositories;

/// <summary><see cref="IGlobalAssigneeHolidayRepository"/> の EF Core 実装。</summary>
public class GlobalAssigneeHolidayRepository(AppDbContext db) : IGlobalAssigneeHolidayRepository
{
    /// <summary>指定グローバル担当者の個人休日を日付順で取得する。</summary>
    /// <param name="globalAssigneeId">グローバル担当者ID。</param>
    /// <returns>個人休日のリスト。</returns>
    public Task<List<GlobalAssigneeHoliday>> GetByGlobalAssigneeAsync(int globalAssigneeId)
        => db.GlobalAssigneeHolidays.Where(h => h.GlobalAssigneeId == globalAssigneeId).OrderBy(h => h.Date).ToListAsync();

    /// <summary>グローバル担当者の個人休日を新規作成する。</summary>
    /// <param name="holiday">作成する休日。</param>
    /// <returns>DB に保存された休日。</returns>
    public async Task<GlobalAssigneeHoliday> CreateAsync(GlobalAssigneeHoliday holiday)
    {
        db.GlobalAssigneeHolidays.Add(holiday);
        try
        {
            await db.SaveChangesAsync();
            return holiday;
        }
        catch
        {
            db.Entry(holiday).State = EntityState.Detached;
            throw;
        }
    }

    /// <summary>グローバル担当者の個人休日を削除する。</summary>
    /// <param name="id">休日ID。</param>
    public async Task DeleteAsync(int id)
    {
        await db.GlobalAssigneeHolidays.Where(h => h.Id == id).ExecuteDeleteAsync();
    }
}
