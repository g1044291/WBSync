using Microsoft.AspNetCore.Components;
using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Components.Gantt;

/// <summary>
/// ガントチャートの列見出しから開くフィルターの中身。操作するたびに <see cref="FilterChanged"/> で条件を通知する。
/// 列を切り替えるときは <c>@key</c> で作り直すこと（入力中の値は開いたときの条件から初期化するため）。
/// </summary>
public partial class GanttColumnFilterMenu
{
    /// <summary>フィルターを開いた列。</summary>
    [Parameter, EditorRequired] public GanttFilterKind Column { get; set; }

    /// <summary>現在の絞り込み条件。</summary>
    [Parameter, EditorRequired] public GanttColumnFilter Filter { get; set; } = new();

    /// <summary>絞り込み条件が変わったときに呼ばれる。</summary>
    [Parameter] public EventCallback<GanttColumnFilter> FilterChanged { get; set; }

    /// <summary>タスク名の選択肢にするルートノード群。</summary>
    [Parameter] public List<TaskNode> TaskRoots { get; set; } = [];

    /// <summary>タグの選択肢（表示順）。</summary>
    [Parameter] public IReadOnlyList<FilterOption<string>> TagOptions { get; set; } = [];

    /// <summary>担当者の選択肢（表示順）。</summary>
    [Parameter] public IReadOnlyList<FilterOption<int?>> AssigneeOptions { get; set; } = [];

    /// <summary>「閉じる」が押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback OnClose { get; set; }

    /// <summary>表示中の条件の種類。タスク名列ではタブで「タスク」と「タグ」を切り替える。</summary>
    private GanttFilterKind _kind;
    private GanttFilterEditor? _editor;

    /// <summary>開いた列に応じて、最初に表示する条件の種類を決める。</summary>
    protected override void OnInitialized()
        => _kind = Column == GanttFilterKind.TaskName && Filter.TagNames is not null && Filter.TaskIds is null
            ? GanttFilterKind.Tag
            : Column;

    /// <summary>表示中の種類の条件と、入力中の値を解除する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private Task ClearAsync()
    {
        _editor?.ResetInput();
        return FilterChanged.InvokeAsync(Filter.Clear(_kind));
    }
}
