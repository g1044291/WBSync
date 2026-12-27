using Microsoft.AspNetCore.Components;
using WBSync.Models;
using WBSync.Repositories.Interfaces;

namespace WBSync.Components.Modals;

/// <summary>グローバル担当者マスタ設定モーダルのコードビハインド。</summary>
public partial class GlobalAssigneeSettingsModal
{
    /// <summary>モーダルの開閉状態。</summary>
    [Parameter] public bool IsOpen { get; set; }

    /// <summary>モーダルを閉じるときに呼び出されるコールバック。</summary>
    [Parameter] public EventCallback OnClose { get; set; }

    /// <summary>グローバル担当者リポジトリ。</summary>
    [Parameter, EditorRequired] public IGlobalAssigneeRepository GlobalAssigneeRepo { get; set; } = null!;

    private List<GlobalAssignee> _assignees = [];

    private bool _isAdding;
    private string _newName = string.Empty;
    private decimal _newCoefficient = 1.0m;
    private bool _disableAdd;
    private StatusMessage? _addStatus;

    private int? _editingId;
    private string _editName = string.Empty;
    private decimal _editCoefficient = 1.0m;
    private bool _disableEdit;
    private StatusMessage? _editStatus;

    /// <summary>詳細モーダルを表示中のグローバル担当者ID。<see langword="null"/> の場合は一覧を表示する。</summary>
    private int? _detailId;

    /// <summary>モーダルが開かれたときにマスタ一覧を読み込む。</summary>
    protected override async Task OnParametersSetAsync()
    {
        if (IsOpen && !_assignees.Any())
            _assignees = await GlobalAssigneeRepo.GetAllAsync();
    }

    /// <summary>モーダルを閉じる。</summary>
    private async Task HandleClose()
    {
        _isAdding = false;
        _editingId = null;
        _addStatus = null;
        _editStatus = null;
        await OnClose.InvokeAsync();
    }

    #region 追加

    /// <summary>追加フォームを表示する。</summary>
    private void StartAdding()
    {
        _newName = string.Empty;
        _newCoefficient = 1.0m;
        _addStatus = null;
        _editingId = null;
        _isAdding = true;
    }

    /// <summary>追加フォームをキャンセルする。</summary>
    private void CancelAdding()
    {
        _isAdding = false;
        _addStatus = null;
    }

    /// <summary>グローバル担当者を追加する。</summary>
    private async Task AddAssignee()
    {
        _addStatus = null;
        if (string.IsNullOrWhiteSpace(_newName)) { _addStatus = StatusMessage.Error("担当者名を入力してください"); return; }
        if (_newCoefficient <= 0) { _addStatus = StatusMessage.Error("生産性係数は 0 より大きい値を入力してください"); return; }

        _disableAdd = true;
        try
        {
            await GlobalAssigneeRepo.CreateAsync(new GlobalAssignee { Name = _newName.Trim(), ProductivityCoefficient = _newCoefficient });
            _isAdding = false;
            _assignees = await GlobalAssigneeRepo.GetAllAsync();
        }
        catch (Exception ex)
        {
            _addStatus = StatusMessage.Error(
                ex.InnerException?.Message.Contains("UNIQUE") == true
                    ? "同じ名前の担当者がすでに登録されています"
                    : $"エラー: {ex.InnerException?.Message ?? ex.Message}");
        }
        finally
        {
            _disableAdd = false;
        }
    }

    #endregion

    #region 編集

    /// <summary>指定行をインライン編集モードにする。</summary>
    private void StartEditing(GlobalAssignee g)
    {
        _isAdding = false;
        _addStatus = null;
        _editingId = g.Id;
        _editName = g.Name;
        _editCoefficient = g.ProductivityCoefficient;
        _editStatus = null;
    }

    /// <summary>インライン編集をキャンセルする。</summary>
    private void CancelEditing()
    {
        _editingId = null;
        _editStatus = null;
    }

    /// <summary>グローバル担当者名と生産性係数を保存する。</summary>
    private async Task SaveAssignee(GlobalAssignee g)
    {
        _editStatus = null;
        if (string.IsNullOrWhiteSpace(_editName)) { _editStatus = StatusMessage.Error("担当者名を入力してください"); return; }
        if (_editCoefficient <= 0) { _editStatus = StatusMessage.Error("生産性係数は 0 より大きい値を入力してください"); return; }

        _disableEdit = true;
        try
        {
            g.Name = _editName.Trim();
            g.ProductivityCoefficient = _editCoefficient;
            await GlobalAssigneeRepo.UpdateAsync(g);
            _editingId = null;
            _assignees = await GlobalAssigneeRepo.GetAllAsync();
        }
        catch (Exception ex)
        {
            _editStatus = StatusMessage.Error(
                ex.InnerException?.Message.Contains("UNIQUE") == true
                    ? "同じ名前の担当者がすでに登録されています"
                    : $"エラー: {ex.InnerException?.Message ?? ex.Message}");
        }
        finally
        {
            _disableEdit = false;
        }
    }

    #endregion

    #region 詳細

    /// <summary>一覧に代えてグローバル担当者詳細モーダルを表示する。入力中の追加・編集フォームは破棄する。</summary>
    /// <param name="id">グローバル担当者ID。</param>
    private void OpenDetail(int id)
    {
        CancelAdding();
        CancelEditing();
        _detailId = id;
    }

    /// <summary>グローバル担当者詳細モーダルを閉じ、変更後の内容で一覧を表示し直す。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task CloseDetail()
    {
        _assignees = await GlobalAssigneeRepo.GetAllAsync();
        _detailId = null;
    }

    #endregion

    #region 削除

    /// <summary>グローバル担当者を削除する。</summary>
    private async Task DeleteAssignee(int id)
    {
        try
        {
            await GlobalAssigneeRepo.DeleteAsync(id);
            _assignees = await GlobalAssigneeRepo.GetAllAsync();
        }
        catch (Exception ex)
        {
            _editStatus = StatusMessage.Error($"削除に失敗しました: {ex.InnerException?.Message ?? ex.Message}");
        }
    }

    #endregion
}
