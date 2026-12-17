using Microsoft.AspNetCore.Components;
using WBSync.Models;

namespace WBSync.Components.Pages;

/// <summary>担当者詳細画面のコードビハインド。</summary>
public partial class AssigneeDetail
{
    /// <summary>プロジェクトID。</summary>
    [Parameter] public int ProjectId { get; set; }

    /// <summary>担当者ID。</summary>
    [Parameter] public int AssigneeId { get; set; }

    private Assignee? _assignee;
    private GlobalAssignee? _linkedGlobal;
    private string _editName = string.Empty;
    private bool _disableSaveName;
    private StatusMessage? _nameStatus;
    private bool _nameSaved;

    private decimal _editCoefficient = 1.0m;
    private bool _coefficientSaving;
    private string? _coefficientError;
    private bool _coefficientSaved;

    private List<AssigneeHoliday> _holidays = [];
    private bool _addHolidayOpen;
    private DateOnly? _newHolidayDate;
    private string _newHolidayMemo = string.Empty;
    private bool _disableSaveHoliday;
    private StatusMessage? _holidayStatus;

    private bool _unlinkConfirmOpen;

    /// <inheritdoc/>
    protected override async Task OnInitializedAsync()
    {
        var assignees = await AssigneeRepo.GetByProjectAsync(ProjectId);
        _assignee = assignees.FirstOrDefault(a => a.Id == AssigneeId);
        if (_assignee is null)
        {
            Nav.NavigateTo($"/assignees/{ProjectId}");
            return;
        }
        _editName = _assignee.Name;
        _editCoefficient = _assignee.ProductivityCoefficient;

        if (_assignee.GlobalAssigneeId.HasValue)
        {
            var allGlobals = await GlobalAssigneeRepo.GetAllAsync();
            _linkedGlobal = allGlobals.FirstOrDefault(g => g.Id == _assignee.GlobalAssigneeId);
        }

        _holidays = await HolidayRepo.GetByAssigneeAsync(AssigneeId);
    }

    /// <summary>担当者名を保存する。</summary>
    private async Task SaveName()
    {
        _nameStatus = null;
        _nameSaved = false;
        if (string.IsNullOrWhiteSpace(_editName))
        {
            _nameStatus = StatusMessage.Error("担当者名を入力してください");
            return;
        }
        _disableSaveName = true;
        try
        {
            _assignee!.Name = _editName.Trim();
            await AssigneeRepo.UpdateAsync(_assignee);
            _nameSaved = true;
        }
        catch (Exception ex)
        {
            _nameStatus = StatusMessage.Error($"エラーが発生しました: {ex.InnerException?.Message ?? ex.Message}");
        }
        finally
        {
            _disableSaveName = false;
        }
    }

    /// <summary>生産性係数を保存する。</summary>
    private async Task SaveCoefficient()
    {
        _coefficientError = null;
        _coefficientSaved = false;
        if (_editCoefficient <= 0)
        {
            _coefficientError = "生産性係数は 0 より大きい値を入力してください";
            return;
        }
        _coefficientSaving = true;
        try
        {
            _assignee!.ProductivityCoefficient = _editCoefficient;
            await AssigneeRepo.UpdateAsync(_assignee);
            _coefficientSaved = true;
        }
        catch (Exception ex)
        {
            _coefficientError = $"エラーが発生しました: {ex.InnerException?.Message ?? ex.Message}";
        }
        finally
        {
            _coefficientSaving = false;
        }
    }

    #region グローバルマスタ連携解除

    /// <summary>グローバルマスタ連携解除確認ダイアログを開く。</summary>
    private void OpenUnlinkConfirm() => _unlinkConfirmOpen = true;

    /// <summary>グローバルマスタ連携解除確認ダイアログを閉じる。</summary>
    private void CloseUnlinkConfirm() => _unlinkConfirmOpen = false;

    /// <summary>グローバルマスタとの連携を解除してプロジェクト専用担当者にする。</summary>
    private async Task UnlinkGlobal()
    {
        if (_assignee is null) return;
        try
        {
            _assignee.GlobalAssigneeId = null;
            await AssigneeRepo.UpdateAsync(_assignee);
            _linkedGlobal = null;
            _unlinkConfirmOpen = false;
        }
        catch (Exception ex)
        {
            _nameStatus = StatusMessage.Error($"連携解除に失敗しました: {ex.InnerException?.Message ?? ex.Message}");
            _unlinkConfirmOpen = false;
        }
    }

    #endregion

    #region 個人休日

    /// <summary>個人休日追加モーダルを開く。</summary>
    private void OpenAddHoliday()
    {
        _newHolidayDate = null;
        _newHolidayMemo = string.Empty;
        _holidayStatus = null;
        _addHolidayOpen = true;
    }

    /// <summary>個人休日追加モーダルを閉じる。</summary>
    private void CloseAddHoliday()
    {
        _addHolidayOpen = false;
        _holidayStatus = null;
    }

    /// <summary>新しい個人休日を作成する。</summary>
    private async Task AddHoliday()
    {
        _holidayStatus = null;
        if (_newHolidayDate is null)
        {
            _holidayStatus = StatusMessage.Error("日付を入力してください");
            return;
        }
        _disableSaveHoliday = true;
        try
        {
            await HolidayRepo.CreateAsync(new AssigneeHoliday
            {
                AssigneeId = AssigneeId,
                Date = _newHolidayDate.Value,
                Memo = string.IsNullOrWhiteSpace(_newHolidayMemo) ? null : _newHolidayMemo.Trim()
            });
            _addHolidayOpen = false;
            _holidays = await HolidayRepo.GetByAssigneeAsync(AssigneeId);
        }
        catch (Exception ex)
        {
            _holidayStatus = StatusMessage.Error(
                ex.InnerException?.Message.Contains("UNIQUE") == true
                    ? "同じ日付がすでに登録されています"
                    : $"エラー: {ex.InnerException?.Message ?? ex.Message}");
        }
        finally
        {
            _disableSaveHoliday = false;
        }
    }

    /// <summary>個人休日を削除する。</summary>
    private async Task DeleteHoliday(int holidayId)
    {
        try
        {
            await HolidayRepo.DeleteAsync(holidayId);
            _holidays = await HolidayRepo.GetByAssigneeAsync(AssigneeId);
        }
        catch (Exception ex)
        {
            _holidayStatus = StatusMessage.Error($"削除に失敗しました: {ex.InnerException?.Message ?? ex.Message}");
        }
    }

    #endregion

    /// <summary>日付を表示用にフォーマットする。</summary>
    /// <param name="date">日付。</param>
    /// <returns>yyyy/MM/dd 形式の文字列。</returns>
    private static string FormatDate(DateOnly date) => date.ToString("yyyy/MM/dd");

    /// <summary>担当者一覧画面に戻る。</summary>
    private void GoBack() => Nav.NavigateTo($"/assignees/{ProjectId}");
}
