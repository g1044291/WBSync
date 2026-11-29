using WBSync.Models;

namespace WBSync.Components.Pages;

/// <summary>プロジェクト一覧画面のコードビハインド。</summary>
public partial class ProjectList
{
    private List<Project> _projects = [];

#if DEBUG
    private const bool _isDebug = true;
#else
    private const bool _isDebug = false;
#endif

    private bool _createModalOpen;
    private bool _holidayModalOpen;
    private bool _assigneeModalOpen;
    private bool _menuOpen;
    private bool _completedExpanded;
    private bool _disableChangeStatus;
    private StatusMessage? _statusMessage;

    /// <summary>通常表示するプロジェクト（未着手・進行中）。</summary>
    private List<Project> _activeProjects = [];

    /// <summary>アコーディオン内に表示する完了プロジェクト。完了日時の新しい順。</summary>
    private List<Project> _completedProjects = [];

    /// <inheritdoc/>
    protected override async Task OnInitializedAsync()
    {
        await LoadProjectsAsync();
    }

    /// <summary>プロジェクト一覧を読み込み、未着手・進行中と完了に振り分ける。</summary>
    private async Task LoadProjectsAsync()
    {
        _projects = await ProjectRepo.GetAllAsync();
        _activeProjects = _projects.Where(p => p.Status != ProjectStatus.Completed).ToList();
        _completedProjects = _projects
            .Where(p => p.Status == ProjectStatus.Completed)
            .OrderByDescending(p => p.CompletedAt, StringComparer.Ordinal)
            .ThenBy(p => p.Id)
            .ToList();
    }

    /// <summary>ガントチャート画面に遷移する。</summary>
    private void GoToGantt(int projectId) => Nav.NavigateTo($"/gantt/{projectId}");

    #region ステータス

    /// <summary>完了プロジェクトのアコーディオンの開閉を切り替える。</summary>
    private void ToggleCompleted() => _completedExpanded = !_completedExpanded;

    /// <summary>プロジェクトのステータスを変更し、一覧を再読み込みする。</summary>
    /// <param name="project">対象プロジェクト。</param>
    /// <param name="status">変更後のステータス（<see cref="ProjectStatus"/> のいずれか）。</param>
    private async Task ChangeStatus(Project project, string status)
    {
        _statusMessage = null;
        _disableChangeStatus = true;
        try
        {
            await ProjectRepo.UpdateStatusAsync(project.Id, status);
            await LoadProjectsAsync();
        }
        catch (Exception ex)
        {
            _statusMessage = StatusMessage.Error($"ステータスの変更に失敗しました: {ex.InnerException?.Message ?? ex.Message}");
        }
        finally
        {
            _disableChangeStatus = false;
        }
    }

    /// <summary>完了日時を表示用にフォーマットする。</summary>
    /// <param name="completedAt">yyyy-MM-dd HH:mm:ss 形式の完了日時。</param>
    /// <returns>「yyyy/MM/dd 完了」形式の文字列。未設定・解析不可の場合は空文字。</returns>
    private static string FormatCompletedAt(string? completedAt)
        => DateTime.TryParse(completedAt, out var d) ? $"{d:yyyy/MM/dd} 完了" : string.Empty;

    #endregion

    /// <summary>ハンバーガーメニューの開閉を切り替える。</summary>
    private void ToggleMenu() => _menuOpen = !_menuOpen;

    /// <summary>ハンバーガーメニューを閉じる。</summary>
    private void CloseMenu() => _menuOpen = false;

    /// <summary>メニューから横断ビュー画面へ遷移する。</summary>
    private void HandleMenuCrossProjectView()
    {
        _menuOpen = false;
        GoToCrossProjectView();
    }

    /// <summary>メニューから休日設定モーダルを開く。</summary>
    private void HandleMenuHoliday()
    {
        _menuOpen = false;
        OpenHolidayModal();
    }

    /// <summary>メニューから担当者設定モーダルを開く。</summary>
    private void HandleMenuAssignee()
    {
        _menuOpen = false;
        OpenAssigneeModal();
    }

    /// <summary>複数プロジェクトを横断して表示するWBS画面に遷移する。</summary>
    private void GoToCrossProjectView() => Nav.NavigateTo("/cross-project");

    /// <summary>プロジェクト作成モーダルを開く。</summary>
    private void OpenCreateModal() => _createModalOpen = true;

    /// <summary>プロジェクト作成モーダルを閉じる。</summary>
    private void CloseCreateModal() => _createModalOpen = false;

    /// <summary>プロジェクト作成完了時にリストを更新する。</summary>
    private async Task HandleProjectCreated(Project _)
    {
        _createModalOpen = false;
        await LoadProjectsAsync();
    }

    /// <summary>休日設定モーダルを開く。</summary>
    private void OpenHolidayModal() => _holidayModalOpen = true;

    /// <summary>休日設定モーダルを閉じる。</summary>
    private void CloseHolidayModal() => _holidayModalOpen = false;

    /// <summary>担当者設定モーダルを開く。</summary>
    private void OpenAssigneeModal() => _assigneeModalOpen = true;

    /// <summary>担当者設定モーダルを閉じる。</summary>
    private void CloseAssigneeModal() => _assigneeModalOpen = false;

    /// <summary>開発メニュー画面に遷移する。</summary>
    private void GoToDev() => Nav.NavigateTo("/dev");
}
