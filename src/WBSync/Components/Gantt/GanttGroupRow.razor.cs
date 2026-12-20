using Microsoft.AspNetCore.Components;
using WBSync.Enums;
using WBSync.Helpers;
using WBSync.Models;

namespace WBSync.Components.Gantt;

/// <summary>ガントチャートのタスク以外の行（横断ビューのプロジェクト見出し行・「タスクが登録されていません」等のメッセージ行）。</summary>
public partial class GanttGroupRow
{
    /// <summary>表示する行。</summary>
    [Parameter, EditorRequired] public GanttGroupRowItem Item { get; set; } = null!;

    /// <summary>タイムラインの列一覧。</summary>
    [Parameter, EditorRequired] public IReadOnlyList<ChartColumn> Columns { get; set; } = [];

    /// <summary>タイムラインのスケール。</summary>
    [Parameter] public ChartScale Scale { get; set; }

    /// <summary>今日の日付。</summary>
    [Parameter] public DateOnly Today { get; set; }

    /// <summary>タイムラインで要素として描く列（色分け・月の境目）。</summary>
    private List<TimelineColumnMark> _columnMarks = [];

    #region Lifecycle

    /// <summary>パラメーターに合わせて、タイムラインで要素として描く列を求める。</summary>
    protected override void OnParametersSet()
        => _columnMarks = GanttChartLayoutHelper.BuildTimelineColumnMarks(Scale, Columns, Today);

    #endregion

    #region 表示ヘルパー

    /// <summary>行の種別に応じた CSS クラス名を返す。</summary>
    /// <returns>プロジェクト見出し行は "is-project-header"、メッセージ行は "is-message"。</returns>
    private string GetKindClass() => Item.Kind switch
    {
        GanttGroupRowKind.ProjectHeader => "is-project-header",
        _ => "is-message"
    };

    #endregion
}
