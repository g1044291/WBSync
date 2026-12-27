using Microsoft.AspNetCore.Components;
using WBSync.Models;

namespace WBSync.Components.Modals;

/// <summary>プロジェクトの担当者設定モーダルのコードビハインド。担当者の一覧・追加と、担当者詳細モーダルの表示を行う。</summary>
public partial class AssigneeSettingsModal
{
    /// <summary>モーダルの開閉状態。</summary>
    [Parameter] public bool IsOpen { get; set; }

    /// <summary>担当者を管理するプロジェクトのID。</summary>
    [Parameter, EditorRequired] public int ProjectId { get; set; }

    /// <summary>モーダルを閉じるときに呼び出されるコールバック。</summary>
    [Parameter] public EventCallback OnClose { get; set; }

    /// <summary>開いている間に担当者・個人休日を変更した場合に、モーダルを閉じた後に呼び出されるコールバック。</summary>
    [Parameter] public EventCallback OnChanged { get; set; }

    private List<Assignee> _assignees = [];
    private List<GlobalAssignee> _globalAssignees = [];
    /// <summary>直前の描画時の開閉状態。開いた瞬間に一覧を読み込み直すために使う。</summary>
    private bool _wasOpen;
    /// <summary>モーダルを開いてから担当者・個人休日を変更したか。</summary>
    private bool _hasChanges;

    private bool _isAdding;
    private bool _addFromGlobal = true;
    private int? _selectedGlobalId;
    private string _newName = string.Empty;
    private decimal _newCoefficient = 1.0m;
    private bool _disableAdd;
    private StatusMessage? _addStatus;

    /// <summary>詳細モーダルを表示中の担当者ID。<see langword="null"/> の場合は一覧を表示する。</summary>
    private int? _detailId;

    /// <summary>モーダルが開かれたときに担当者一覧とグローバル担当者マスタを読み込み、入力状態を初期化する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    protected override async Task OnParametersSetAsync()
    {
        var isOpening = IsOpen && !_wasOpen;
        _wasOpen = IsOpen;
        if (!isOpening) return;

        _hasChanges = false;
        _detailId = null;
        CancelAdding();
        _assignees = await AssigneeRepo.GetByProjectAsync(ProjectId);
        _globalAssignees = await GlobalAssigneeRepo.GetAllAsync();
    }

    /// <summary>モーダルを閉じる。担当者・個人休日を変更していた場合は呼び出し元に通知する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task HandleClose()
    {
        await OnClose.InvokeAsync();
        if (_hasChanges)
            await OnChanged.InvokeAsync();
    }

    #region 追加

    /// <summary>追加フォームを表示する。</summary>
    private void StartAdding()
    {
        SetAddMode(true);
        _isAdding = true;
    }

    /// <summary>追加フォームをキャンセルする。</summary>
    private void CancelAdding()
    {
        _isAdding = false;
        _addStatus = null;
    }

    /// <summary>追加方法を切り替え、入力内容を初期化する。</summary>
    /// <param name="fromGlobal">グローバル担当者から選択する場合は <see langword="true"/>、プロジェクト専用で追加する場合は <see langword="false"/>。</param>
    private void SetAddMode(bool fromGlobal)
    {
        _addFromGlobal = fromGlobal;
        _selectedGlobalId = null;
        _newName = string.Empty;
        _newCoefficient = 1.0m;
        _addStatus = null;
    }

    /// <summary>グローバル担当者がこのプロジェクトに追加済みかを判定する。</summary>
    /// <param name="globalAssigneeId">グローバル担当者ID。</param>
    /// <returns>追加済みの場合は <see langword="true"/>。</returns>
    private bool IsAlreadyAdded(int globalAssigneeId) => _assignees.Any(a => a.GlobalAssigneeId == globalAssigneeId);

    /// <summary>入力内容を検証し、担当者を追加する（グローバルから選択、またはプロジェクト専用）。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task AddAssignee()
    {
        _addStatus = null;
        var assignee = new Assignee
        {
            ProjectId = ProjectId,
            SortOrder = _assignees.Count > 0 ? _assignees.Max(a => a.SortOrder) + 1 : 0
        };

        if (_addFromGlobal)
        {
            if (_globalAssignees.FirstOrDefault(g => g.Id == _selectedGlobalId) is not { } selected)
            {
                _addStatus = StatusMessage.Error("担当者を選択してください");
                return;
            }
            if (IsAlreadyAdded(selected.Id))
            {
                _addStatus = StatusMessage.Error("選択した担当者はすでにプロジェクトに追加されています");
                return;
            }
            assignee.GlobalAssigneeId = selected.Id;
            assignee.Name = selected.Name;
            assignee.ProductivityCoefficient = selected.ProductivityCoefficient;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(_newName)) { _addStatus = StatusMessage.Error("担当者名を入力してください"); return; }
            if (_newCoefficient <= 0) { _addStatus = StatusMessage.Error("生産性係数は 0 より大きい値を入力してください"); return; }
            assignee.Name = _newName.Trim();
            assignee.ProductivityCoefficient = _newCoefficient;
        }

        _disableAdd = true;
        try
        {
            await AssigneeRepo.CreateAsync(assignee);
            _hasChanges = true;
            _isAdding = false;
            _assignees = await AssigneeRepo.GetByProjectAsync(ProjectId);
        }
        catch (Exception ex)
        {
            _addStatus = StatusMessage.Error(
                ex.InnerException?.Message.Contains("UNIQUE") == true
                    ? "同じ名前の担当者がすでに登録されています"
                    : $"エラーが発生しました: {ex.InnerException?.Message ?? ex.Message}");
        }
        finally
        {
            _disableAdd = false;
        }
    }

    #endregion

    #region 詳細

    /// <summary>一覧に代えて担当者詳細モーダルを表示する。入力中の追加フォームは破棄する。</summary>
    /// <param name="assigneeId">担当者ID。</param>
    private void OpenDetail(int assigneeId)
    {
        CancelAdding();
        _detailId = assigneeId;
    }

    /// <summary>担当者詳細モーダルを閉じ、変更後の内容で一覧を表示し直す。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task CloseDetail()
    {
        _assignees = await AssigneeRepo.GetByProjectAsync(ProjectId);
        _detailId = null;
    }

    #endregion
}
