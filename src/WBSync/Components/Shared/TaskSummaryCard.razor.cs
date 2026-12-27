using Microsoft.AspNetCore.Components;
using WBSync.Helpers;
using WBSync.Models;

namespace WBSync.Components.Shared;

/// <summary>件数・進捗率・前倒し/遅れを、担当者・フェーズ・タグなどの行ごとに一覧表示する、折りたたみ可能な集計カード。</summary>
public partial class TaskSummaryCard
{
    /// <summary>カードのタイトル。折りたたみ中はこれだけを表示する。</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = string.Empty;

    /// <summary>展開中にタイトルの右へ表示する操作部品（月の切り替えなど）。不要な場合は <see langword="null"/>。</summary>
    [Parameter] public RenderFragment? HeaderContent { get; set; }

    /// <summary>行の見出し列のタイトル（「担当者」「フェーズ」など）。</summary>
    [Parameter, EditorRequired] public string NameHeader { get; set; } = string.Empty;

    /// <summary>表示する集計結果。</summary>
    [Parameter, EditorRequired] public TaskSummary Summary { get; set; } = default!;

    /// <summary>終了日が未設定のため集計に含めていないタスクの件数。0 の場合は表示しない。</summary>
    [Parameter] public int UnscheduledCount { get; set; }

    /// <summary>カードを展開表示している場合は <see langword="true"/>。初期状態は折りたたみ。</summary>
    private bool _expanded;

    /// <summary>カードの展開状態を切り替える。</summary>
    private void Toggle() => _expanded = !_expanded;

    /// <summary>進捗率を表示用にフォーマットする。</summary>
    /// <param name="progress">進捗率（0〜100）。対象タスクがない場合は <see langword="null"/>。</param>
    /// <returns>「n%」形式の文字列。算出不可の場合は "-"。</returns>
    /// <remarks>
    /// 未完了のタスクが残っているのに「100%」と表示されないよう、小数点以下は切り捨てる。
    /// 浮動小数の誤差で1%小さく表示されるのを防ぐため、切り捨て前に小数第6位で丸める。
    /// </remarks>
    private static string FormatProgress(double? progress)
        => progress is { } value ? $"{Math.Floor(Math.Round(value, 6)):0}%" : "-";

    /// <summary>前倒し/遅れ（人日）を表示用にフォーマットする。</summary>
    /// <param name="delayWorkDays">前倒し/遅れ（人日）。</param>
    /// <returns>前倒しは「+n人日」、遅れは「-n人日」、0は「0人日」。</returns>
    private static string FormatDelay(double delayWorkDays)
        => $"{(delayWorkDays > 0 ? "+" : "")}{PersonDayHelper.FormatWorkDays(delayWorkDays)}人日";

    /// <summary>前倒し/遅れの文字色用 CSS クラスを返す。</summary>
    /// <param name="delayWorkDays">前倒し/遅れ（人日）。</param>
    /// <returns>前倒しは <c>value-positive</c>、遅れは <c>value-negative</c>、0は空文字。</returns>
    private static string DelayClass(double delayWorkDays) => delayWorkDays switch
    {
        > 0 => "value-positive",
        < 0 => "value-negative",
        _ => string.Empty
    };
}
