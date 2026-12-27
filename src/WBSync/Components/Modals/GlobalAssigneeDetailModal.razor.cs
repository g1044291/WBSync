using Microsoft.AspNetCore.Components;
using WBSync.Models;

namespace WBSync.Components.Modals;

/// <summary>グローバル担当者詳細モーダルのコードビハインド。</summary>
/// <remarks>開くたびに入力状態を初期化するため、呼び出し元は開いている間だけこのコンポーネントを描画する。</remarks>
public partial class GlobalAssigneeDetailModal
{
    /// <summary>グローバル担当者ID。</summary>
    [Parameter, EditorRequired] public int GlobalAssigneeId { get; set; }

    /// <summary>モーダルを閉じるときに呼び出されるコールバック。</summary>
    [Parameter] public EventCallback OnClose { get; set; }

    private GlobalAssignee? _globalAssignee;
    private string _editName = string.Empty;
    private bool _disableSaveName;
    private StatusMessage? _nameStatus;

    private decimal _editCoefficient = 1.0m;
    private bool _disableSaveCoefficient;
    private StatusMessage? _coefficientStatus;

    private List<PersonalHolidayItem> _holidays = [];

    /// <summary>グローバル担当者と個人休日を読み込む。担当者が見つからない場合はモーダルを閉じる。</summary>
    /// <returns>非同期処理のタスク。</returns>
    protected override async Task OnInitializedAsync()
    {
        var all = await GlobalAssigneeRepo.GetAllAsync();
        var globalAssignee = all.FirstOrDefault(g => g.Id == GlobalAssigneeId);
        if (globalAssignee is null)
        {
            await OnClose.InvokeAsync();
            return;
        }
        _editName = globalAssignee.Name;
        _editCoefficient = globalAssignee.ProductivityCoefficient;
        await LoadHolidaysAsync();
        _globalAssignee = globalAssignee;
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
        var oldName = _globalAssignee!.Name;
        try
        {
            _globalAssignee.Name = _editName.Trim();
            await GlobalAssigneeRepo.UpdateAsync(_globalAssignee);
            _nameStatus = new StatusMessage("保存しました", false);
        }
        catch (Exception ex)
        {
            _globalAssignee.Name = oldName;
            _nameStatus = StatusMessage.Error(
                ex.InnerException?.Message.Contains("UNIQUE") == true
                    ? "同じ名前の担当者がすでに登録されています"
                    : $"エラーが発生しました: {ex.InnerException?.Message ?? ex.Message}");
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
        var oldCoefficient = _globalAssignee!.ProductivityCoefficient;
        try
        {
            _globalAssignee.ProductivityCoefficient = _editCoefficient;
            await GlobalAssigneeRepo.UpdateAsync(_globalAssignee);
            _coefficientStatus = new StatusMessage("保存しました", false);
        }
        catch (Exception ex)
        {
            _globalAssignee.ProductivityCoefficient = oldCoefficient;
            _coefficientStatus = StatusMessage.Error($"エラーが発生しました: {ex.InnerException?.Message ?? ex.Message}");
        }
        finally
        {
            _disableSaveCoefficient = false;
        }
    }

    #endregion

    #region 個人休日

    /// <summary>個人休日の一覧を読み込む。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task LoadHolidaysAsync()
        => _holidays = (await HolidayRepo.GetByGlobalAssigneeAsync(GlobalAssigneeId))
            .Select(h => new PersonalHolidayItem(h.Id, h.Date, h.Memo))
            .ToList();

    /// <summary>個人休日を追加する。</summary>
    /// <param name="holiday">追加する休日の入力内容。</param>
    /// <returns>非同期処理のタスク。</returns>
    /// <remarks>保存時の例外は <see cref="Shared.PersonalHolidaySection"/> がエラーとして表示する。</remarks>
    private async Task AddHoliday(PersonalHolidayItem holiday)
    {
        await HolidayRepo.CreateAsync(new GlobalAssigneeHoliday
        {
            GlobalAssigneeId = GlobalAssigneeId,
            Date = holiday.Date,
            Memo = holiday.Memo
        });
        await LoadHolidaysAsync();
    }

    /// <summary>個人休日を削除する。</summary>
    /// <param name="holidayId">削除する休日ID。</param>
    /// <returns>非同期処理のタスク。</returns>
    /// <remarks>削除時の例外は <see cref="Shared.PersonalHolidaySection"/> がエラーとして表示する。</remarks>
    private async Task DeleteHoliday(int holidayId)
    {
        await HolidayRepo.DeleteAsync(holidayId);
        await LoadHolidaysAsync();
    }

    #endregion
}
