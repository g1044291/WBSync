using Microsoft.EntityFrameworkCore;
using WBSync.Data;
using WBSync.Helpers;
using WBSync.Enums;
using WBSync.Models;
using WBSync.Repositories.Interfaces;

namespace WBSync.Repositories;

/// <summary><see cref="IProjectRepository"/> の EF Core 実装。</summary>
public class ProjectRepository(AppDbContext db) : IProjectRepository
{
    /// <summary>全プロジェクトを ID 順で取得する。</summary>
    /// <returns>プロジェクトのリスト。</returns>
    public Task<List<Project>> GetAllAsync()
        => db.Projects.OrderBy(p => p.Id).ToListAsync();

    /// <summary>プロジェクトを新規作成する。</summary>
    /// <param name="project">作成するプロジェクト。</param>
    /// <returns>DB に保存されたプロジェクト。</returns>
    public async Task<Project> CreateAsync(Project project)
    {
        var now = DateTimeHelper.Now();
        project.CreatedAt = now;
        project.UpdatedAt = now;
        db.Projects.Add(project);
        try
        {
            await db.SaveChangesAsync();
            return project;
        }
        catch
        {
            db.Entry(project).State = EntityState.Detached;
            throw;
        }
    }

    /// <summary>プロジェクト名を変更する。</summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <param name="name">変更後のプロジェクト名。入力チェック（空欄不可・前後空白の除去）は呼び出し側で行う。</param>
    /// <returns>更新後のプロジェクト。</returns>
    public async Task<Project> UpdateNameAsync(int projectId, string name)
    {
        var project = await db.Projects.FindAsync(projectId)
            ?? throw new InvalidOperationException($"プロジェクトが見つかりません（ID: {projectId}）");

        project.Name = name;
        project.UpdatedAt = DateTimeHelper.Now();
        await SaveOrRevertAsync(project);
        return project;
    }

    /// <summary>プロジェクトを削除する。</summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <remarks>配下の担当者・タスク・タグ・実績などは DB の ON DELETE CASCADE により連鎖削除される。</remarks>
    public async Task DeleteAsync(int projectId)
    {
        await db.Projects.Where(p => p.Id == projectId).ExecuteDeleteAsync();
    }

    /// <summary>プロジェクトのステータスを変更する。</summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <param name="status">変更後のステータス。</param>
    /// <returns>更新後のプロジェクト。</returns>
    /// <remarks>完了に変更した場合は完了日時に現在日時を記録し、それ以外に変更した場合は完了日時をクリアする。</remarks>
    public async Task<Project> UpdateStatusAsync(int projectId, ProjectStatus status)
    {
        var project = await db.Projects.FindAsync(projectId)
            ?? throw new InvalidOperationException($"プロジェクトが見つかりません（ID: {projectId}）");

        var now = DateTimeHelper.Now();
        project.Status = status;
        project.CompletedAt = status == ProjectStatus.Completed ? now : null;
        project.UpdatedAt = now;
        await SaveOrRevertAsync(project);
        return project;
    }

    /// <summary>プロジェクトのステータスが未着手であれば進行中に変更する。</summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <remarks>実績の記録時に呼び出す。未着手以外（進行中・完了）の場合は何もしない。</remarks>
    public async Task StartIfNotStartedAsync(int projectId)
    {
        var project = await db.Projects.FindAsync(projectId);
        if (project is null || project.Status != ProjectStatus.NotStarted) return;

        project.Status = ProjectStatus.InProgress;
        project.UpdatedAt = DateTimeHelper.Now();
        await SaveOrRevertAsync(project);
    }

    /// <summary>変更を保存する。保存に失敗した場合は追跡中エンティティの値を DB 上の値に戻してから例外を再送出する。</summary>
    /// <param name="project">変更したプロジェクト。</param>
    private async Task SaveOrRevertAsync(Project project)
    {
        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            await db.Entry(project).ReloadAsync();
            throw;
        }
    }
}
