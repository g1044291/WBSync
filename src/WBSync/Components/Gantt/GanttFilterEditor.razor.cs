using System.Globalization;
using Microsoft.AspNetCore.Components;
using WBSync.Enums;
using WBSync.Helpers;
using WBSync.Models;

namespace WBSync.Components.Gantt;

/// <summary>
/// 絞り込み条件1種類分の入力欄。列見出しのフィルターと、絞り込みの設定モーダルで共用する。
/// 操作するたびに <see cref="FilterChanged"/> で条件を通知する。
/// </summary>
/// <remarks>
/// 入力中の値は表示したときの条件から初期化し、その後の <see cref="Filter"/> の変更には追従しない。
/// 条件を外から解除するときは、<see cref="ResetInput"/> も呼ぶこと（エラーのまま反映していない入力も消すため）。
/// </remarks>
public partial class GanttFilterEditor
{
    /// <summary>入力する条件の種類。</summary>
    [Parameter, EditorRequired] public GanttFilterKind Kind { get; set; }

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

    private string _searchText = string.Empty;
    private DateOnly? _from;
    private DateOnly? _to;
    private bool _includesUnset = true;
    private string? _minProgress;
    private string? _maxProgress;
    /// <summary>範囲の入力エラー。エラーの間は条件に反映しない。</summary>
    private string? _error;

    /// <summary>現在の条件から、入力欄の初期値を設定する。</summary>
    protected override void OnInitialized()
    {
        if ((Kind == GanttFilterKind.StartDate ? Filter.StartDate : Filter.EndDate) is { } range)
            (_from, _to, _includesUnset) = range;
        _minProgress = Filter.Progress?.Min?.ToString(CultureInfo.InvariantCulture);
        _maxProgress = Filter.Progress?.Max?.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>入力中の値とエラーを消し、絞り込んでいないときの状態に戻す。条件の解除は通知しない。</summary>
    public void ResetInput()
    {
        _searchText = string.Empty;
        _from = _to = null;
        _includesUnset = true;
        _minProgress = _maxProgress = null;
        _error = null;
    }

    /// <summary>変更後の絞り込み条件を通知する。</summary>
    /// <param name="filter">変更後の絞り込み条件。</param>
    /// <returns>非同期処理のタスク。</returns>
    private Task ChangeAsync(GanttColumnFilter filter) => FilterChanged.InvokeAsync(filter);

    #region タスク名

    /// <summary>タスクのチェックの状態を返す。</summary>
    /// <param name="node">対象ノード。</param>
    /// <param name="selectedLeafIds">選択されているリーフタスクのIDセット。</param>
    /// <returns>配下（自身を含む）のリーフタスクの選択状態。一部だけ選択されている場合は <see langword="null"/>。</returns>
    private static bool? GetTaskState(TaskNode node, IReadOnlySet<int> selectedLeafIds)
    {
        var leaves = TaskTreeHelper.GetAllLeafNodes([node]).ToList();
        var count = leaves.Count(l => selectedLeafIds.Contains(l.Task.Id));
        return count == leaves.Count ? true : count == 0 ? false : null;
    }

    /// <summary>タスクの選択を切り替える。親タスクの場合は配下をまとめて切り替える。</summary>
    /// <param name="node">対象ノード。</param>
    /// <param name="isChecked">変更後のチェックの状態。</param>
    /// <returns>非同期処理のタスク。</returns>
    private Task ToggleTaskAsync(TaskNode node, bool isChecked)
    {
        var leafIds = GanttFilterHelper.GetSelectedLeafIds(TaskRoots, Filter.TaskIds);
        var targetIds = TaskTreeHelper.GetAllLeafNodes([node]).Select(l => l.Task.Id);
        if (isChecked) leafIds.UnionWith(targetIds);
        else leafIds.ExceptWith(targetIds);
        return ChangeAsync(Filter with { TaskIds = GanttFilterHelper.BuildTaskSelection(TaskRoots, leafIds) });
    }

    #endregion

    #region 範囲

    /// <summary>日付の期間の入力を反映する。期間が逆転している場合はエラーを表示し、条件は変えない。</summary>
    /// <param name="from">期間の開始。</param>
    /// <param name="to">期間の終了。</param>
    /// <param name="includesUnset">日付が未設定のタスクも表示するか。</param>
    /// <returns>非同期処理のタスク。</returns>
    private Task ChangeDateRangeAsync(DateOnly? from, DateOnly? to, bool includesUnset)
    {
        (_from, _to, _includesUnset) = (from, to, includesUnset);
        _error = from > to ? "ToはFrom以降の日付にしてください" : null;
        if (_error is not null) return Task.CompletedTask;

        var range = from is null && to is null && includesUnset ? null : new DateRangeFilter(from, to, includesUnset);
        return ChangeAsync(Kind == GanttFilterKind.StartDate
            ? Filter with { StartDate = range }
            : Filter with { EndDate = range });
    }

    /// <summary>進捗率の範囲の入力を反映する。範囲外・逆転している場合はエラーを表示し、条件は変えない。</summary>
    /// <param name="minText">下限の入力値。</param>
    /// <param name="maxText">上限の入力値。</param>
    /// <returns>非同期処理のタスク。</returns>
    private Task ChangeProgressAsync(string? minText, string? maxText)
    {
        (_minProgress, _maxProgress) = (minText, maxText);
        var isValid = TryParseProgress(minText, out var min) & TryParseProgress(maxText, out var max);
        _error = !isValid ? "0〜100の整数で入力してください"
            : min > max ? "上限は下限以上にしてください" : null;
        if (_error is not null) return Task.CompletedTask;

        return ChangeAsync(Filter with { Progress = min is null && max is null ? null : new ProgressRangeFilter(min, max) });
    }

    /// <summary>進捗率の入力値を変換する。</summary>
    /// <param name="text">入力値。</param>
    /// <param name="value">変換した値。未入力の場合は <see langword="null"/>。</param>
    /// <returns>未入力、または 0〜100 の整数の場合は <see langword="true"/>。</returns>
    private static bool TryParseProgress(string? text, out int? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text)) return true;
        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) || parsed > 100) return false;
        value = parsed;
        return true;
    }

    #endregion
}
