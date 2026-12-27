using Microsoft.AspNetCore.Components;
using WBSync.Models;

namespace WBSync.Components.Pages;

/// <summary>グローバル担当者詳細画面のコードビハインド。</summary>
public partial class GlobalAssigneeDetail
{
    /// <summary>グローバル担当者ID。</summary>
    [Parameter] public int GlobalAssigneeId { get; set; }

    /// <summary>横断ビューの担当者設定モーダルから開いたかどうか（クエリ文字列 <c>fromCrossProject</c>）。戻り先の切り替えに使う。</summary>
    [SupplyParameterFromQuery(Name = "fromCrossProject")]
    public bool IsFromCrossProject { get; set; }

    private GlobalAssignee? _globalAssignee;
    private string _editName = string.Empty;
    private bool _disableSaveName;
    private StatusMessage? _nameStatus;
    private bool _nameSaved;

    private decimal _editCoefficient = 1.0m;
    private bool _disableSaveCoefficient;
    private StatusMessage? _coefficientStatus;
    private bool _coefficientSaved;

    private List<GlobalAssigneeHoliday> _holidays = [];
    private bool _addHolidayOpen;
    private DateOnly? _newHolidayDate;
    private string _newHolidayMemo = string.Empty;
    private bool _disableSaveHoliday;
    private StatusMessage? _holidayStatus;

    /// <inheritdoc/>
    protected override async Task OnInitializedAsync()
    {
        var all = await GlobalAssigneeRepo.GetAllAsync();
        _globalAssignee = all.FirstOrDefault(g => g.Id == GlobalAssigneeId);
        if (_globalAssignee is null)
        {
            GoBack();
            return;
        }
        _editName = _globalAssignee.Name;
        _editCoefficient = _globalAssignee.ProductivityCoefficient;

        _holidays = await HolidayRepo.GetByGlobalAssigneeAsync(GlobalAssigneeId);
    }

    #region 基本情報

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
        var oldName = _globalAssignee!.Name;
        try
        {
            _globalAssignee.Name = _editName.Trim();
            await GlobalAssigneeRepo.UpdateAsync(_globalAssignee);
            _nameSaved = true;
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
    private async Task SaveCoefficient()
    {
        _coefficientStatus = null;
        _coefficientSaved = false;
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
            _coefficientSaved = true;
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
            await HolidayRepo.CreateAsync(new GlobalAssigneeHoliday
            {
                GlobalAssigneeId = GlobalAssigneeId,
                Date = _newHolidayDate.Value,
                Memo = string.IsNullOrWhiteSpace(_newHolidayMemo) ? null : _newHolidayMemo.Trim()
            });
            _addHolidayOpen = false;
            _holidays = await HolidayRepo.GetByGlobalAssigneeAsync(GlobalAssigneeId);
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
    /// <param name="holidayId">削除する休日ID。</param>
    private async Task DeleteHoliday(int holidayId)
    {
        try
        {
            await HolidayRepo.DeleteAsync(holidayId);
            _holidays = await HolidayRepo.GetByGlobalAssigneeAsync(GlobalAssigneeId);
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

    /// <summary>呼び出し元の画面（プロジェクト一覧または横断ビュー）に戻り、担当者設定モーダルを開き直す。</summary>
    private void GoBack() => Nav.NavigateTo(IsFromCrossProject ? "/cross-project?assigneeSettings=true" : "/?assigneeSettings=true");
}
