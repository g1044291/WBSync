using WBSync.Models;

namespace WBSync.Repositories.Interfaces;

/// <summary>マイルストーンリポジトリのインターフェース。</summary>
public interface IMilestoneRepository
{
    /// <summary>指定プロジェクトのマイルストーンを日付順（同日は登録順）で取得する。</summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <returns>マイルストーンのリスト。</returns>
    Task<List<Milestone>> GetByProjectAsync(int projectId);

    /// <summary>マイルストーンを新規作成する。</summary>
    /// <param name="milestone">作成するマイルストーン。入力チェック（名前の空欄不可・前後空白の除去）は呼び出し側で行う。</param>
    /// <returns>DB に保存されたマイルストーン。</returns>
    Task<Milestone> CreateAsync(Milestone milestone);

    /// <summary>マイルストーンの名前と日付を変更する。</summary>
    /// <param name="id">マイルストーンID。</param>
    /// <param name="name">変更後の名前。入力チェックは呼び出し側で行う。</param>
    /// <param name="date">変更後の日付。</param>
    Task UpdateAsync(int id, string name, DateOnly date);

    /// <summary>マイルストーンを削除する。</summary>
    /// <param name="id">マイルストーンID。</param>
    Task DeleteAsync(int id);
}
