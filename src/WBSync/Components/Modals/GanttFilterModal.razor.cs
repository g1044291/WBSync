using Microsoft.AspNetCore.Components;
using WBSync.Components.Gantt;
using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Components.Modals;

/// <summary>
/// ガントチャートのすべての絞り込み条件をまとめて設定するモーダル。
/// 列見出しのフィルターと同じ条件を扱い、操作するたびに <see cref="FilterChanged"/> で通知する。
/// </summary>
public partial class GanttFilterModal
{
    /// <summary>モーダルを表示するか。</summary>
    [Parameter] public bool IsOpen { get; set; }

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

    /// <summary>モーダルを閉じるときに呼ばれる。</summary>
    [Parameter] public EventCallback OnClose { get; set; }

    /// <summary>条件を並べる順序。タスク名の下は2列で並ぶため、一覧から選ぶもの同士・開始日と終了日が隣り合うようにする。</summary>
    private static readonly IReadOnlyList<GanttFilterKind> SectionKinds =
    [
        GanttFilterKind.TaskName,
        GanttFilterKind.Tag, GanttFilterKind.Assignee,
        GanttFilterKind.Status, GanttFilterKind.Progress,
        GanttFilterKind.StartDate, GanttFilterKind.EndDate,
    ];

    /// <summary>条件の種類ごとの入力欄。</summary>
    private readonly Dictionary<GanttFilterKind, GanttFilterEditor> _editors = [];

    /// <summary>指定した種類の条件と、入力中の値を解除する。</summary>
    /// <param name="kind">解除する絞り込みの種類。</param>
    /// <returns>非同期処理のタスク。</returns>
    private Task ClearAsync(GanttFilterKind kind)
    {
        _editors[kind].ResetInput();
        return FilterChanged.InvokeAsync(Filter.Clear(kind));
    }

    /// <summary>すべての条件と、入力中の値を解除する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    private Task ClearAllAsync()
    {
        foreach (var editor in _editors.Values)
            editor.ResetInput();
        return FilterChanged.InvokeAsync(new GanttColumnFilter());
    }
}
