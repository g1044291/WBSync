using Microsoft.AspNetCore.Components;
using WBSync.Models;

namespace WBSync.Components.Modals;

/// <summary>担当者詳細モーダルのコードビハインド。</summary>
/// <remarks>開くたびに入力状態を初期化するため、呼び出し元は開いている間だけこのコンポーネントを描画する。</remarks>
public partial class AssigneeDetailModal
{
    /// <summary>プロジェクトID。</summary>
    [Parameter, EditorRequired] public int ProjectId { get; set; }

    /// <summary>担当者ID。</summary>
    [Parameter, EditorRequired] public int AssigneeId { get; set; }

    /// <summary>モーダルを閉じるときに呼び出されるコールバック。</summary>
    [Parameter] public EventCallback OnClose { get; set; }

    /// <summary>担当者または個人休日の変更を保存するたびに呼び出されるコールバック。</summary>
    [Parameter] public EventCallback OnChanged { get; set; }

    private Assignee? _assignee;
    /// <summary>連携中のグローバル担当者。連携していない場合は <see langword="null"/>。</summary>
    private GlobalAssignee? _linkedGlobal;
    private string _editName = string.Empty;
    private bool _disableSaveName;
    private StatusMessage? _nameStatus;

    private decimal _editCoefficient = 1.0m;
    private bool _disableSaveCoefficient;
    private StatusMessage? _coefficientStatus;

    private List<PersonalHolidayItem> _holidays = [];

    private bool _unlinkConfirmOpen;

    /// <summary>担当者・連携先のグローバル担当者・個人休日を読み込む。担当者が見つからない場合はモーダルを閉じる。</summary>
    /// <returns>非同期処理のタスク。</returns>
    protected override async Task OnInitializedAsync()
    {
        var assignees = await AssigneeRepo.GetByProjectAsync(ProjectId);
        var assignee = assignees.FirstOrDefault(a => a.Id == AssigneeId);
        if (assignee is null)
        {
            await OnClose.InvokeAsync();
            return;
        }
        _editName = assignee.Name;
        _editCoefficient = assignee.ProductivityCoefficient;

        if (assignee.GlobalAssigneeId.HasValue)
        {
            var allGlobals = await GlobalAssigneeRepo.GetAllAsync();
            _linkedGlobal = allGlobals.FirstOrDefault(g => g.Id == assignee.GlobalAssigneeId);
        }

        await LoadHolidaysAsync();
        _assignee = assignee;
    }

    #region 基本情報

    /// <summary>担当者名を保存する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task SaveName()
    {
        _nameStatus = null;
        if (string.IsNullOrWhiteSpace(_editName))
        {
            _nameStatus = StatusMessage.Error("担当者名を入力してください");
            return;
        }
        _disableSaveName = true;
        var oldName = _assignee!.Name;
        try
        {
            _assignee.Name = _editName.Trim();
            await AssigneeRepo.UpdateAsync(_assignee);
            _nameStatus = new StatusMessage("保存しました", false);
            await OnChanged.InvokeAsync();
        }
        catch (Exception ex)
        {
            _assignee.Name = oldName;
            _nameStatus = StatusMessage.Error($"エラーが発生しました: {ex.InnerException?.Message ?? ex.Message}");
        }
        finally
        {
            _disableSaveName = false;
        }
    }

    /// <summary>生産性係数を保存する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task SaveCoefficient()
    {
        _coefficientStatus = null;
        if (_editCoefficient <= 0)
        {
            _coefficientStatus = StatusMessage.Error("生産性係数は 0 より大きい値を入力してください");
            return;
        }
        _disableSaveCoefficient = true;
        var oldCoefficient = _assignee!.ProductivityCoefficient;
        try
        {
            _assignee.ProductivityCoefficient = _editCoefficient;
            await AssigneeRepo.UpdateAsync(_assignee);
            _coefficientStatus = new StatusMessage("保存しました", false);
            await OnChanged.InvokeAsync();
        }
        catch (Exception ex)
        {
            _assignee.ProductivityCoefficient = oldCoefficient;
            _coefficientStatus = StatusMessage.Error($"エラーが発生しました: {ex.InnerException?.Message ?? ex.Message}");
        }
        finally
        {
            _disableSaveCoefficient = false;
        }
    }

    #endregion

    #region グローバルマスタ連携解除

    /// <summary>グローバルマスタ連携解除確認ダイアログを開く。</summary>
    private void OpenUnlinkConfirm() => _unlinkConfirmOpen = true;

    /// <summary>グローバルマスタ連携解除確認ダイアログを閉じる。</summary>
    private void CloseUnlinkConfirm() => _unlinkConfirmOpen = false;

    /// <summary>グローバルマスタとの連携を解除してプロジェクト専用担当者にする。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task UnlinkGlobal()
    {
        _unlinkConfirmOpen = false;
        _nameStatus = null;
        var oldGlobalId = _assignee!.GlobalAssigneeId;
        try
        {
            _assignee.GlobalAssigneeId = null;
            // 参照が残っていると、保存時に EF Core が外部キーを連携先のIDへ戻してしまう
            _assignee.GlobalAssignee = null;
            await AssigneeRepo.UpdateAsync(_assignee);
            _linkedGlobal = null;
            await OnChanged.InvokeAsync();
        }
        catch (Exception ex)
        {
            _assignee.GlobalAssigneeId = oldGlobalId;
            _nameStatus = StatusMessage.Error($"連携解除に失敗しました: {ex.InnerException?.Message ?? ex.Message}");
        }
    }

    #endregion

    #region 個人休日

    /// <summary>個人休日の一覧を読み込む。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task LoadHolidaysAsync()
        => _holidays = (await HolidayRepo.GetByAssigneeAsync(AssigneeId))
            .Select(h => new PersonalHolidayItem(h.Id, h.Date, h.Memo))
            .ToList();

    /// <summary>個人休日を追加する。</summary>
    /// <param name="holiday">追加する休日の入力内容。</param>
    /// <returns>非同期処理のタスク。</returns>
    /// <remarks>保存時の例外は <see cref="Shared.PersonalHolidaySection"/> がエラーとして表示する。</remarks>
    private async Task AddHoliday(PersonalHolidayItem holiday)
    {
        await HolidayRepo.CreateAsync(new AssigneeHoliday
        {
            AssigneeId = AssigneeId,
            Date = holiday.Date,
            Memo = holiday.Memo
        });
        await OnChanged.InvokeAsync();
        await LoadHolidaysAsync();
    }

    /// <summary>個人休日を削除する。</summary>
    /// <param name="holidayId">削除する休日ID。</param>
    /// <returns>非同期処理のタスク。</returns>
    /// <remarks>削除時の例外は <see cref="Shared.PersonalHolidaySection"/> がエラーとして表示する。</remarks>
    private async Task DeleteHoliday(int holidayId)
    {
        await HolidayRepo.DeleteAsync(holidayId);
        await OnChanged.InvokeAsync();
        await LoadHolidaysAsync();
    }

    #endregion
}
