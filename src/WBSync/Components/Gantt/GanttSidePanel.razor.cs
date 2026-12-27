using Microsoft.AspNetCore.Components;
using WBSync.Models;

namespace WBSync.Components.Gantt;

/// <summary>ガントチャート画面の右側に置く、「要対応」と「担当者の負荷」のパネル。</summary>
public partial class GanttSidePanel
{
    /// <summary>要対応（期限超過・予定の重複）の一覧。</summary>
    [Parameter, EditorRequired] public IReadOnlyList<GanttAlert> Alerts { get; set; } = [];

    /// <summary>担当者ごとの直近の割り当て状況。</summary>
    [Parameter, EditorRequired] public IReadOnlyList<AssigneeLoad> Loads { get; set; } = [];

    /// <summary>「担当者の負荷」の集計期間の表示。</summary>
    [Parameter] public string PeriodLabel { get; set; } = string.Empty;

    /// <summary>負荷バーの長さと色のインラインスタイルを返す。長さは稼働日数に対する割り当ての割合（最大100%）。</summary>
    /// <param name="load">対象の割り当て状況。</param>
    /// <returns>インラインスタイル。</returns>
    private static string GetFillStyle(AssigneeLoad load)
    {
        var percent = load.AvailableDays > 0 ? Math.Min(100, load.AssignedDays * 100 / load.AvailableDays) : 0;
        return $"width:{percent}%;--bar-color:{load.Color}";
    }

    /// <summary>負荷の補足（重複日数・空き日数）を返す。</summary>
    /// <param name="load">対象の割り当て状況。</param>
    /// <returns>表示する文字列。</returns>
    private static string GetNote(AssigneeLoad load)
        => (load.OverlapDays, load.FreeDays) switch
        {
            ( > 0, > 0) => $"{load.OverlapDays}日重複・空き{load.FreeDays}日",
            ( > 0, _) => $"{load.OverlapDays}日重複",
            _ => $"空き{load.FreeDays}日"
        };
}
