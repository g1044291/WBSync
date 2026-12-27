using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using WBSync.Enums;
using WBSync.Helpers;
using WBSync.Models;

namespace WBSync.Components.Gantt;

/// <summary>ガントチャートのタスク1行分（タスク一覧のセル、タイムラインの色分け・区切り線、タスクバー）。</summary>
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

    /// <summary>バーに担当者のアイコンを表示するか（担当者が割り当てられた末端タスク）。</summary>
    [Parameter] public bool HasAssignee { get; set; }

    /// <summary>バーの色（担当者の表示色。CSS のカラー値）。</summary>
    [Parameter] public string BarColor { get; set; } = AssigneeColorHelper.UnassignedColor;

    /// <summary>進捗率（0〜100）。親タスクは配下の末端タスクから算出した値。表示しない場合は <see langword="null"/>。</summary>
    [Parameter] public int? ProgressPercent { get; set; }

    /// <summary>同一担当者の別タスクと稼働日が重複している日数。0 の場合は警告を表示しない。</summary>
    [Parameter] public int OverlapDays { get; set; }

    /// <summary>終了日を過ぎても完了していない場合の超過日数。0 の場合は警告を表示しない。</summary>
    [Parameter] public int OverdueDays { get; set; }

    /// <summary>先行タスクの終了日以前に開始する場合の、先行タスクの情報。<see langword="null"/> の場合は警告を表示しない。</summary>
    [Parameter] public PredecessorConflict? PredecessorConflict { get; set; }

    /// <summary>この行のバーをドラッグしている間に表示する吹き出し。ドラッグ中でない場合は <see langword="null"/>。</summary>
    [Parameter] public GanttBarDragTip? DragTip { get; set; }

    /// <summary>子タスクの見積工数合計が親タスクの見積工数を超えている場合に警告を表示するか。</summary>
    [Parameter] public bool ShowWorkDaysOverflowWarning { get; set; }

    /// <summary>担当者の個人休日。<see langword="null"/> の場合は個人休日を色分けしない。</summary>
    [Parameter] public IReadOnlySet<DateOnly>? PersonalHolidays { get; set; }

    /// <summary>ダブルクリック編集・右クリックメニュー・バーのドラッグを有効にするか。</summary>
    [Parameter] public bool Editable { get; set; }

    /// <summary>タスク一覧のセルがダブルクリックされたときに呼ばれる。</summary>
    [Parameter] public EventCallback<TaskNode> OnDoubleClick { get; set; }

    /// <summary>タスク一覧のセルが右クリックされたときに呼ばれる。</summary>
    [Parameter] public EventCallback<GanttRowContextMenuArgs> OnContextMenu { get; set; }

    /// <summary>展開／折りたたみボタンが押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback<TaskNode> OnToggleExpand { get; set; }

    /// <summary>
    /// バーをドラッグで動かせるか。完了したタスクは誤って日程を変えないよう対象外とする。
    /// </summary>
    private bool IsDraggable => Editable && !Node.HasChildren && Node.Task.Status != WbsTaskStatus.Completed;

    /// <summary>タイムラインで要素として描く列（色分け・月の境目）。</summary>
    private List<TimelineColumnMark> _columnMarks = [];

    #region Lifecycle

    /// <summary>パラメーターに合わせて、タイムラインで要素として描く列を求める。</summary>
    protected override void OnParametersSet()
        => _columnMarks = GanttChartLayoutHelper.BuildTimelineColumnMarks(Scale, Columns, Today, PersonalHolidays);

    #endregion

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

    /// <summary>日付をガントチャート表示用にフォーマットする。</summary>
    /// <param name="date">日付。未設定の場合は <see langword="null"/>。</param>
    /// <returns>M/d 形式の文字列。未設定の場合は "-"。</returns>
    private static string FormatDate(DateOnly? date) => date?.ToString("M/d") ?? "-";

    /// <summary>末端タスクのバーに適用する CSS クラス名を返す。</summary>
    /// <returns>進み具合（完了・着手済み・未着手）、警告の有無、ドラッグの可否・状態を表すクラス名。</returns>
    private string GetBarClass()
    {
        var state = Node.Task.Status == WbsTaskStatus.Completed ? "is-done"
            : Node.Task.Status == WbsTaskStatus.InProgress || Node.Task.Progress > 0 ? "is-active"
            : "is-todo";
        if (OverlapDays > 0 || OverdueDays > 0) state += " is-warning";
        if (IsDraggable) state += " is-draggable";
        if (DragTip is not null) state += " is-moving";
        return state;
    }

    /// <summary>担当者のアイコンに表示する1文字を返す。</summary>
    /// <param name="name">担当者名。</param>
    /// <returns>担当者名の先頭の文字（サロゲートペア・結合文字は1文字として扱う）。</returns>
    private static string GetInitial(string name)
        => System.Globalization.StringInfo.GetNextTextElement(name);

    /// <summary>子タスクの見積工数合計が親タスクの見積工数を超えている場合の警告ツールチップ文言を返す。</summary>
    /// <returns>具体的な数値差を含む警告メッセージ。</returns>
    private string GetWorkDaysOverflowTooltip()
        => $"子タスクの見積工数合計（{Node.DirectChildrenWorkDaysSum:0.##}人日）が" +
           $"親タスクの見積工数（{Node.Task.WorkDays:0.##}人日）を" +
           $"{Node.WorkDaysOverflowAmount:0.##}人日超過しています";

    #endregion
}
