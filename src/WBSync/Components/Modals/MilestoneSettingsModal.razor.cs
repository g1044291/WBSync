using Microsoft.AspNetCore.Components;
using WBSync.Models;

namespace WBSync.Components.Modals;

/// <summary>
/// マイルストーン管理モーダルのコードビハインド。プロジェクトのマイルストーン（名前・日付）を追加・編集・削除する。
/// </summary>
public partial class MilestoneSettingsModal
{
    /// <summary>新規追加フォームを表示中であることを表す <see cref="_editingId"/> の値。</summary>
    private const int NewId = 0;

    /// <summary>モーダルの開閉状態。</summary>
    [Parameter] public bool IsOpen { get; set; }

    /// <summary>マイルストーンを管理するプロジェクトのID。</summary>
    [Parameter, EditorRequired] public int ProjectId { get; set; }

    /// <summary>モーダルを閉じるときに呼び出されるコールバック。</summary>
    [Parameter] public EventCallback OnClose { get; set; }

    /// <summary>マイルストーンを追加・編集・削除したときに、最新の一覧（日付順）を渡して呼び出されるコールバック。</summary>
    [Parameter] public EventCallback<List<Milestone>> OnChanged { get; set; }

    private List<Milestone> _milestones = [];
    /// <summary>直前の描画時の開閉状態。開いた瞬間に一覧を読み込み直すために使う。</summary>
    private bool _wasOpen;
    /// <summary>編集中のマイルストーンID。新規追加中は <see cref="NewId"/>、編集していない場合は <see langword="null"/>。</summary>
    private int? _editingId;
    private DateOnly? _editDate;
    private string _editName = string.Empty;
    private bool _disableSave;
    private StatusMessage? _status;
    /// <summary>削除の確認ダイアログの対象。<see langword="null"/> の場合はダイアログを表示しない。</summary>
    private Milestone? _deleteTarget;

    /// <summary>モーダルが開かれたときにマイルストーン一覧を読み込み、入力状態を初期化する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    protected override async Task OnParametersSetAsync()
    {
        if (IsOpen && !_wasOpen)
        {
            _editingId = null;
            _status = null;
            _milestones = await MilestoneRepo.GetByProjectAsync(ProjectId);
        }
        _wasOpen = IsOpen;
    }

    /// <summary>モーダルを閉じる。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task HandleClose()
    {
        _editingId = null;
        _status = null;
        await OnClose.InvokeAsync();
    }

    #region 追加・編集

    /// <summary>新規追加フォームを表示する。</summary>
    private void StartAdding()
    {
        _editingId = NewId;
        _editDate = null;
        _editName = string.Empty;
        _status = null;
    }

    /// <summary>指定したマイルストーンの編集フォームを表示する。</summary>
    /// <param name="milestone">編集するマイルストーン。</param>
    private void StartEditing(Milestone milestone)
    {
        _editingId = milestone.Id;
        _editDate = milestone.Date;
        _editName = milestone.Name;
        _status = null;
    }

    /// <summary>追加・編集フォームを閉じる。</summary>
    private void CancelEditing()
    {
        _editingId = null;
        _status = null;
    }

    /// <summary>入力内容を検証し、マイルストーンを新規作成または更新する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task SaveEditing()
    {
        _status = null;
        var name = _editName.Trim();
        if (_editDate is not { } date) { _status = StatusMessage.Error("日付を入力してください"); return; }
        if (name.Length == 0) { _status = StatusMessage.Error("マイルストーン名を入力してください"); return; }

        _disableSave = true;
        try
        {
            if (_editingId == NewId)
                await MilestoneRepo.CreateAsync(new Milestone { ProjectId = ProjectId, Name = name, Date = date });
            else if (_editingId is { } id)
                await MilestoneRepo.UpdateAsync(id, name, date);

            _editingId = null;
            await ReloadAsync();
        }
        catch (Exception ex)
        {
            _status = StatusMessage.Error($"保存に失敗しました: {ex.InnerException?.Message ?? ex.Message}");
        }
        finally
        {
            _disableSave = false;
        }
    }

    #endregion

    #region 削除

    /// <summary>削除の確認ダイアログを表示する。</summary>
    /// <param name="milestone">削除するマイルストーン。</param>
    private void ShowDeleteConfirm(Milestone milestone)
    {
        _status = null;
        _deleteTarget = milestone;
    }

    /// <summary>削除の確認ダイアログで「削除」が押されたとき、マイルストーンを削除する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task HandleDeleteConfirm()
    {
        if (_deleteTarget is not { } target) return;
        _deleteTarget = null;
        try
        {
            await MilestoneRepo.DeleteAsync(target.Id);
            await ReloadAsync();
        }
        catch (Exception ex)
        {
            _status = StatusMessage.Error($"削除に失敗しました: {ex.InnerException?.Message ?? ex.Message}");
        }
    }

    #endregion

    /// <summary>マイルストーン一覧を読み込み直し、<see cref="OnChanged"/> で呼び出し元に通知する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task ReloadAsync()
    {
        _milestones = await MilestoneRepo.GetByProjectAsync(ProjectId);
        await OnChanged.InvokeAsync(_milestones);
    }

    /// <summary>日付を表示用にフォーマットする。</summary>
    /// <param name="date">日付。</param>
    /// <returns>yyyy/MM/dd 形式の文字列。</returns>
    private static string FormatDate(DateOnly date) => date.ToString("yyyy/MM/dd");
}
