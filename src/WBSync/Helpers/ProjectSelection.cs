using Microsoft.Maui.Storage;
using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Helpers;

/// <summary>
/// 複数プロジェクトをまとめて表示する画面の、表示するプロジェクトの選択状態。変更のたびにアプリ内へ保存し、次回復元する。
/// </summary>
/// <param name="preferenceKey">選択状態の保存に使うキー。画面ごとに別のキーを使う。</param>
public sealed class ProjectSelection(string preferenceKey)
{
    /// <summary>保存済みの選択IDのうち、完了プロジェクトのため選択肢から除外しているもの。保存時に書き戻し、再開時に選択状態を復元できるようにする。</summary>
    private HashSet<int> _hiddenSelectedIds = [];

    private HashSet<int> _selectedIds = [];

    /// <summary>選択肢に表示するプロジェクト（未着手・進行中）。</summary>
    public IReadOnlyList<Project> Projects { get; private set; } = [];

    /// <summary>選択中のプロジェクトID。</summary>
    public IReadOnlySet<int> SelectedIds => _selectedIds;

    /// <summary>完了プロジェクトが1件以上存在するか（空データ時のメッセージ切り替えに使用）。</summary>
    public bool HasCompletedProjects { get; private set; }

    /// <summary>全プロジェクトから選択肢を作り、前回保存された選択状態を復元する。削除済みのプロジェクトは選択から除外する。</summary>
    /// <param name="projects">登録されている全プロジェクト。</param>
    public void Restore(IReadOnlyCollection<Project> projects)
    {
        Projects = projects.Where(p => p.Status != ProjectStatus.Completed).ToList();
        HasCompletedProjects = projects.Count > Projects.Count;

        var savedIds = LoadIds();
        _hiddenSelectedIds = projects
            .Where(p => p.Status == ProjectStatus.Completed && savedIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToHashSet();
        _selectedIds = savedIds;
        _selectedIds.IntersectWith(Projects.Select(p => p.Id));
    }

    /// <summary>プロジェクトの選択状態を切り替えて保存する。</summary>
    /// <param name="projectId">対象プロジェクトID。</param>
    public void Toggle(int projectId)
    {
        if (!_selectedIds.Remove(projectId))
            _selectedIds.Add(projectId);

        Preferences.Default.Set(preferenceKey, string.Join(",", _selectedIds.Union(_hiddenSelectedIds)));
    }

    /// <summary>前回保存された選択プロジェクトID一覧を読み込む。</summary>
    /// <returns>選択プロジェクトIDの集合。保存がない場合は空集合。</returns>
    private HashSet<int> LoadIds()
        => Preferences.Default.Get(preferenceKey, string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => int.TryParse(s, out var id) ? id : (int?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToHashSet();
}
