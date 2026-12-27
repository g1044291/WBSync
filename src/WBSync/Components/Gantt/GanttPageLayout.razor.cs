using Microsoft.AspNetCore.Components;
using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Components.Gantt;

/// <summary>
/// ガントチャート画面・横断ビュー・横断稼働時間カレンダーに共通の画面レイアウト（左メニュー・見出し・ガント本体のカード・右パネル）。
/// 画面ごとに異なる部分だけを各パラメーターで渡す。
/// </summary>
public partial class GanttPageLayout
{
    /// <summary>スケールの切り替えボタン（表示順）。</summary>
    private static readonly (ChartScale Scale, string Label)[] _scales =
        [(ChartScale.Day, "日"), (ChartScale.Week, "週"), (ChartScale.Month, "月")];

    /// <summary>画面の見出し。</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = string.Empty;

    /// <summary>見出しの下に表示する、要対応の件数の要約。</summary>
    [Parameter] public string Summary { get; set; } = string.Empty;

    /// <summary>要対応があるか。<see cref="Summary"/> を警告の色で表示する。</summary>
    [Parameter] public bool HasAlerts { get; set; }

    /// <summary>中央のカードの見出し。</summary>
    [Parameter] public string CardTitle { get; set; } = "スケジュール";

    /// <summary>
    /// ガントチャート専用の要素（凡例・<see cref="Filter"/>・「今日」ボタン・スケールの切り替え・<see cref="SidePanel"/>）を表示するか。
    /// カードにガントチャート以外を表示するときは <see langword="false"/> にする。
    /// </summary>
    [Parameter] public bool ShowsGanttTools { get; set; } = true;

    /// <summary>凡例に表示する担当者の表示色（表示順）。「担当者なし」は表示しない。</summary>
    [Parameter] public IReadOnlyList<AssigneeColor> AssigneeColors { get; set; } = [];

    /// <summary>選択中のスケール。</summary>
    [Parameter] public ChartScale Scale { get; set; }

    /// <summary>スケールの切り替えボタンが押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback<ChartScale> ScaleChanged { get; set; }

    /// <summary>「今日」ボタンが押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback OnToday { get; set; }

    /// <summary>左メニュー。</summary>
    [Parameter] public RenderFragment? Sidebar { get; set; }

    /// <summary>見出しの右側に置く操作。</summary>
    [Parameter] public RenderFragment? HeaderActions { get; set; }

    /// <summary>見出しとガント本体の間に表示するエラー等のメッセージ。</summary>
    [Parameter] public RenderFragment? Banner { get; set; }

    /// <summary>凡例と「今日」ボタンの間に置く絞り込み。</summary>
    [Parameter] public RenderFragment? Filter { get; set; }

    /// <summary>中央のカードの中身。</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>ガント本体の右側に置くパネル。</summary>
    [Parameter] public RenderFragment? SidePanel { get; set; }
}
