using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Repositories.Interfaces;

/// <summary>プロジェクトリポジトリのインターフェース。</summary>
public interface IProjectRepository
{
    /// <summary>全プロジェクトを ID 順で取得する。</summary>
    /// <returns>プロジェクトのリスト。</returns>
    Task<List<Project>> GetAllAsync();

    /// <summary>プロジェクトを新規作成する。</summary>
    /// <param name="project">作成するプロジェクト。</param>
    /// <returns>DB に保存されたプロジェクト。</returns>
    Task<Project> CreateAsync(Project project);

    /// <summary>プロジェクト名を変更する。</summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <param name="name">変更後のプロジェクト名。入力チェック（空欄不可・前後空白の除去）は呼び出し側で行う。</param>
    /// <returns>更新後のプロジェクト。</returns>
    Task<Project> UpdateNameAsync(int projectId, string name);

    /// <summary>プロジェクトを削除する。</summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <remarks>配下の担当者・タスク・タグ・実績などは DB の ON DELETE CASCADE により連鎖削除される。</remarks>
    Task DeleteAsync(int projectId);

    /// <summary>プロジェクトのステータスを変更する。</summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <param name="status">変更後のステータス。</param>
    /// <returns>更新後のプロジェクト。</returns>
    /// <remarks>完了に変更した場合は完了日時に現在日時を記録し、それ以外に変更した場合は完了日時をクリアする。</remarks>
    Task<Project> UpdateStatusAsync(int projectId, ProjectStatus status);

    /// <summary>プロジェクトのステータスが未着手であれば進行中に変更する。</summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <remarks>実績の記録時に呼び出す。未着手以外（進行中・完了）の場合は何もしない。</remarks>
    Task StartIfNotStartedAsync(int projectId);
}
