using Microsoft.AspNetCore.Components;
using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Components.Layout;

/// <summary>プロジェクト内の各画面への移動と、フェーズの進捗を表示する左メニュー。ガントチャート画面で使う。</summary>
public partial class ProjectSidebar
{
    /// <summary>表示中のプロジェクトID。</summary>
    [Parameter, EditorRequired] public int ProjectId { get; set; }

    /// <summary>プロジェクトのステータス。完了／再開の項目の切り替えに使う。</summary>
    [Parameter] public ProjectStatus ProjectStatus { get; set; }

    /// <summary>フェーズごとの進捗（WBS順）。空の場合は進捗の欄を表示しない。</summary>
    [Parameter] public IReadOnlyList<PhaseProgress> Phases { get; set; } = [];

    /// <summary>「マイルストーン」が押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback OnMilestones { get; set; }

    /// <summary>「プロジェクトを完了にする」「プロジェクトを再開する」が押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback OnChangeStatus { get; set; }
}
