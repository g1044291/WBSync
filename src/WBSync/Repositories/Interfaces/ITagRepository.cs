using WBSync.Models;

namespace WBSync.Repositories.Interfaces;

/// <summary>タグリポジトリのインターフェース。</summary>
public interface ITagRepository
{
    /// <summary>指定プロジェクトのタグを名前順で取得する。</summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <returns>タグのリスト。</returns>
    Task<List<Tag>> GetByProjectAsync(int projectId);

    /// <summary>指定プロジェクトの全タスクに付与されたタグを、タスクIDごとに名前順で取得する。</summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <returns>タスクID をキー、付与タグ名のリストを値とする辞書。タグのないタスクは含まない。</returns>
    Task<Dictionary<int, List<string>>> GetTagNamesByTaskAsync(int projectId);

    /// <summary>
    /// タスクに付与するタグを指定した名前の集合で置き換える。
    /// プロジェクト内に存在しないタグ名は新規作成し、どのタスクにも付与されなくなったタグは削除する。
    /// </summary>
    /// <param name="projectId">プロジェクトID。</param>
    /// <param name="taskId">対象タスクID。</param>
    /// <param name="tagNames">付与するタグ名のコレクション。前後の空白は除去し、空文字・重複は無視する。</param>
    Task SetTaskTagsAsync(int projectId, int taskId, IEnumerable<string> tagNames);
}
