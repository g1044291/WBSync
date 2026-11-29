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

    /// <summary>プロジェクトのステータスを変更する。</summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <param name="status">変更後のステータス（<see cref="ProjectStatus"/> のいずれか）。</param>
    /// <returns>更新後のプロジェクト。</returns>
    /// <remarks>完了に変更した場合は完了日時に現在日時を記録し、それ以外に変更した場合は完了日時をクリアする。</remarks>
    Task<Project> UpdateStatusAsync(int projectId, string status);

    /// <summary>プロジェクトのステータスが未着手であれば進行中に変更する。</summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <remarks>実績の記録時に呼び出す。未着手以外（進行中・完了）の場合は何もしない。</remarks>
    Task StartIfNotStartedAsync(int projectId);
}
