using Microsoft.AspNetCore.Components;
using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Components.Layout;

/// <summary>中央のカードの表示の切り替え・プロジェクトの設定・フェーズの進捗を表示する左メニュー。ガントチャート画面で使う。</summary>
public partial class ProjectSidebar
{
    /// <summary>中央のカードの表示を切り替える項目（表示順）。</summary>
    private static readonly ProjectView[] _views =
        [ProjectView.Gantt, ProjectView.Dashboard, ProjectView.Effort, ProjectView.WorkloadCalendar];

    /// <summary>中央のカードに表示中の内容。該当する項目を強調表示する。</summary>
    [Parameter] public ProjectView CurrentView { get; set; }

    /// <summary>中央のカードの表示を切り替える項目が押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback<ProjectView> CurrentViewChanged { get; set; }

    /// <summary>プロジェクトのステータス。完了／再開の項目の切り替えに使う。</summary>
    [Parameter] public ProjectStatus ProjectStatus { get; set; }

    /// <summary>フェーズごとの進捗（WBS順）。空の場合は進捗の欄を表示しない。</summary>
    [Parameter] public IReadOnlyList<ProgressItem> PhaseProgresses { get; set; } = [];

    /// <summary>「担当者設定」が押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback OnAssigneeSettings { get; set; }

    /// <summary>「マイルストーン」が押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback OnMilestones { get; set; }

    /// <summary>「プロジェクトを完了にする」「プロジェクトを再開する」が押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback OnChangeStatus { get; set; }
}
