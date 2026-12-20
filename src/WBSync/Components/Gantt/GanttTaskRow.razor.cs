using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using WBSync.Enums;
using WBSync.Helpers;
using WBSync.Models;

namespace WBSync.Components.Gantt;

/// <summary>ガントチャートのタスク1行分（タスク一覧のセル、タイムラインの背景セル、タスクバー）。</summary>
public partial class GanttTaskRow
{
    /// <summary>表示するタスクノード。</summary>
    [Parameter, EditorRequired] public TaskNode Node { get; set; } = null!;

    /// <summary>タイムラインの列一覧。</summary>
    [Parameter, EditorRequired] public IReadOnlyList<ChartColumn> Columns { get; set; } = [];

    /// <summary>タイムラインのスケール。</summary>
    [Parameter] public ChartScale Scale { get; set; }

    /// <summary>チャート表示開始日。タスクバーの位置計算の基準。</summary>
    [Parameter] public DateOnly ChartStart { get; set; }

    /// <summary>今日の日付。</summary>
    [Parameter] public DateOnly Today { get; set; }

    /// <summary>担当者列に表示する文字列。</summary>
    [Parameter] public string AssigneeName { get; set; } = "-";

    /// <summary>タスクに付与されたタグ名。<see langword="null"/> の場合はタグを表示しない。</summary>
    [Parameter] public IReadOnlyList<string>? TagNames { get; set; }

    /// <summary>同一担当者の別タスクと稼働日が重複している警告を表示するか。</summary>
    [Parameter] public bool HasOverlapWarning { get; set; }

    /// <summary>子タスクの見積工数合計が親タスクの見積工数を超えている場合に警告を表示するか。</summary>
    [Parameter] public bool ShowWorkDaysOverflowWarning { get; set; }

    /// <summary>担当者の個人休日。<see langword="null"/> の場合は個人休日を色分けしない。</summary>
    [Parameter] public IReadOnlySet<DateOnly>? PersonalHolidays { get; set; }

    /// <summary>ダブルクリック編集・右クリックメニューを有効にするか。</summary>
    [Parameter] public bool Editable { get; set; }

    /// <summary>タスク一覧のセルがダブルクリックされたときに呼ばれる。</summary>
    [Parameter] public EventCallback<TaskNode> OnDoubleClick { get; set; }

    /// <summary>タスク一覧のセルが右クリックされたときに呼ばれる。</summary>
    [Parameter] public EventCallback<GanttRowContextMenuArgs> OnContextMenu { get; set; }

    /// <summary>展開／折りたたみボタンが押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback<TaskNode> OnToggleExpand { get; set; }

    #region イベント

    /// <summary>タスク一覧のセルのダブルクリックを通知する。編集不可の場合は何もしない。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private Task HandleDoubleClick() => Editable ? OnDoubleClick.InvokeAsync(Node) : Task.CompletedTask;

    /// <summary>タスク一覧のセルの右クリックを通知する。編集不可の場合は何もしない。</summary>
    /// <param name="e">マウスイベント。</param>
    /// <returns>非同期処理のタスク。</returns>
    private Task HandleContextMenu(MouseEventArgs e)
        => Editable ? OnContextMenu.InvokeAsync(new GanttRowContextMenuArgs(Node, e.ClientX, e.ClientY)) : Task.CompletedTask;

    /// <summary>展開／折りたたみボタンの押下を通知する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private Task HandleToggleExpand() => OnToggleExpand.InvokeAsync(Node);

    #endregion

    #region 表示ヘルパー

    /// <summary>タイムラインの背景セルに適用する CSS クラス名を返す。</summary>
    /// <param name="col">対象チャート列。</param>
    /// <returns>背景色のクラス名に、月（月スケールは年）の境目なら "col-group-start" を加えたもの。</returns>
    private string GetColumnClass(ChartColumn col)
        => GanttChartLayoutHelper.GetColumnCssClass(Scale, col, Today, PersonalHolidays)
           + (GanttChartLayoutHelper.IsHeaderGroupStart(Scale, col) ? " col-group-start" : "");

    /// <summary>日付をガントチャート表示用にフォーマットする。</summary>
    /// <param name="date">日付。未設定の場合は <see langword="null"/>。</param>
    /// <returns>M/d 形式の文字列。未設定の場合は "-"。</returns>
    private static string FormatDate(DateOnly? date) => date?.ToString("M/d") ?? "-";

    /// <summary>子タスクの見積工数合計が親タスクの見積工数を超えている場合の警告ツールチップ文言を返す。</summary>
    /// <returns>具体的な数値差を含む警告メッセージ。</returns>
    private string GetWorkDaysOverflowTooltip()
        => $"子タスクの見積工数合計（{Node.DirectChildrenWorkDaysSum:0.##}人日）が" +
           $"親タスクの見積工数（{Node.Task.WorkDays:0.##}人日）を" +
           $"{Node.WorkDaysOverflowAmount:0.##}人日超過しています";

    #endregion
}
