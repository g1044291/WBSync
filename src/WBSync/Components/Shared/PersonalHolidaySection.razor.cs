using Microsoft.AspNetCore.Components;
using WBSync.Models;

namespace WBSync.Components.Shared;

/// <summary>
/// 個人休日の一覧と追加フォームのコードビハインド。担当者詳細モーダルとグローバル担当者詳細モーダルで使う。
/// </summary>
/// <remarks>DB への保存・削除と一覧の再読み込みは呼び出し元が行い、発生した例外はこの部品がエラーとして表示する。</remarks>
public partial class PersonalHolidaySection
{
    /// <summary>表示する個人休日（日付順）。</summary>
    [Parameter, EditorRequired] public IReadOnlyList<PersonalHolidayItem> Holidays { get; set; } = [];

    /// <summary>一覧の上に表示する注記。省略した場合は表示しない。</summary>
    [Parameter] public string? Note { get; set; }

    /// <summary>休日の追加が確定したときに呼び出されるコールバック。</summary>
    [Parameter] public EventCallback<PersonalHolidayItem> OnAdd { get; set; }

    /// <summary>休日の削除ボタンが押されたときに、休日IDを渡して呼び出されるコールバック。</summary>
    [Parameter] public EventCallback<int> OnDelete { get; set; }

    private bool _isAdding;
    private DateOnly? _newDate;
    private string _newMemo = string.Empty;
    private bool _disableAdd;
    private StatusMessage? _status;

    /// <summary>追加フォームを表示する。</summary>
    private void StartAdding()
    {
        _newDate = null;
        _newMemo = string.Empty;
        _status = null;
        _isAdding = true;
    }

    /// <summary>追加フォームをキャンセルする。</summary>
    private void CancelAdding()
    {
        _isAdding = false;
        _status = null;
    }

    /// <summary>入力内容を検証し、個人休日を追加する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task AddHoliday()
    {
        _status = null;
        if (_newDate is not { } date) { _status = StatusMessage.Error("日付を入力してください"); return; }
        if (Holidays.Any(h => h.Date == date)) { _status = StatusMessage.Error("同じ日付がすでに登録されています"); return; }

        _disableAdd = true;
        try
        {
            await OnAdd.InvokeAsync(new PersonalHolidayItem(0, date, string.IsNullOrWhiteSpace(_newMemo) ? null : _newMemo.Trim()));
            _isAdding = false;
        }
        catch (Exception ex)
        {
            _status = StatusMessage.Error(
                ex.InnerException?.Message.Contains("UNIQUE") == true
                    ? "同じ日付がすでに登録されています"
                    : $"エラー: {ex.InnerException?.Message ?? ex.Message}");
        }
        finally
        {
            _disableAdd = false;
        }
    }

    /// <summary>個人休日を削除する。</summary>
    /// <param name="holidayId">削除する休日ID。</param>
    /// <returns>非同期処理のタスク。</returns>
    private async Task DeleteHoliday(int holidayId)
    {
        _status = null;
        try
        {
            await OnDelete.InvokeAsync(holidayId);
        }
        catch (Exception ex)
        {
            _status = StatusMessage.Error($"削除に失敗しました: {ex.InnerException?.Message ?? ex.Message}");
        }
    }

    /// <summary>日付を表示用にフォーマットする。</summary>
    /// <param name="date">日付。</param>
    /// <returns>yyyy/MM/dd 形式の文字列。</returns>
    private static string FormatDate(DateOnly date) => date.ToString("yyyy/MM/dd");
}
