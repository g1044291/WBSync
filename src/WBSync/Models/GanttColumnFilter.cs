using WBSync.Enums;

namespace WBSync.Models;

/// <summary>
/// ガントチャートの列ごとの絞り込み条件。各条件は AND で組み合わせる。
/// 条件が <see langword="null"/> の場合はその項目で絞り込まない。選択式の条件が空の場合は、どのタスクにも一致しない。
/// </summary>
public sealed record GanttColumnFilter
{
    /// <summary><see cref="TagNames"/> で「タグなし」を表す値。</summary>
    public const string NoTag = "";

    /// <summary>
    /// 選択中のタスクID。自身または祖先が含まれるタスクを一致とする。
    /// 配下がすべて選択されている親タスクのIDも含める（後から追加した子タスクも表示するため）。
    /// </summary>
    public IReadOnlySet<int>? TaskIds { get; init; }

    /// <summary>選択中のタグ名。「タグなし」は <see cref="NoTag"/> で表す。</summary>
    public IReadOnlySet<string>? TagNames { get; init; }

    /// <summary>選択中の担当者ID。「未設定」は <see langword="null"/> で表す。</summary>
    public IReadOnlySet<int?>? AssigneeIds { get; init; }

    /// <summary>選択中のステータス。</summary>
    public IReadOnlySet<WbsTaskStatus>? Statuses { get; init; }

    /// <summary>開始日の期間。</summary>
    public DateRangeFilter? StartDate { get; init; }

    /// <summary>終了日の期間。</summary>
    public DateRangeFilter? EndDate { get; init; }

    /// <summary>進捗率の範囲。</summary>
    public ProgressRangeFilter? Progress { get; init; }

    /// <summary>指定した種類の条件で絞り込み中かどうかを返す。</summary>
    /// <param name="kind">絞り込みの種類。</param>
    /// <returns>絞り込み中の場合は <see langword="true"/>。</returns>
    public bool IsActive(GanttFilterKind kind) => kind switch
    {
        GanttFilterKind.TaskName => TaskIds is not null,
        GanttFilterKind.Tag => TagNames is not null,
        GanttFilterKind.Progress => Progress is not null,
        GanttFilterKind.Assignee => AssigneeIds is not null,
        GanttFilterKind.StartDate => StartDate is not null,
        GanttFilterKind.EndDate => EndDate is not null,
        GanttFilterKind.Status => Statuses is not null,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>指定した種類の条件を解除した絞り込み条件を返す。</summary>
    /// <param name="kind">解除する絞り込みの種類。</param>
    /// <returns>解除後の絞り込み条件。</returns>
    public GanttColumnFilter Clear(GanttFilterKind kind) => kind switch
    {
        GanttFilterKind.TaskName => this with { TaskIds = null },
        GanttFilterKind.Tag => this with { TagNames = null },
        GanttFilterKind.Progress => this with { Progress = null },
        GanttFilterKind.Assignee => this with { AssigneeIds = null },
        GanttFilterKind.StartDate => this with { StartDate = null },
        GanttFilterKind.EndDate => this with { EndDate = null },
        GanttFilterKind.Status => this with { Statuses = null },
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}

/// <summary>日付の期間による絞り込み条件。</summary>
/// <param name="From">期間の開始（この日を含む）。<see langword="null"/> の場合は下限なし。</param>
/// <param name="To">期間の終了（この日を含む）。<see langword="null"/> の場合は上限なし。</param>
/// <param name="IncludesUnset">日付が未設定のタスクも一致とするか。</param>
public sealed record DateRangeFilter(DateOnly? From, DateOnly? To, bool IncludesUnset)
{
    /// <summary>日付が条件に一致するかどうかを返す。</summary>
    /// <param name="date">対象の日付。未設定の場合は <see langword="null"/>。</param>
    /// <returns>一致する場合は <see langword="true"/>。</returns>
    public bool Matches(DateOnly? date)
        => date is { } value
            ? (From is null || value >= From) && (To is null || value <= To)
            : IncludesUnset;
}

/// <summary>進捗率の範囲による絞り込み条件。</summary>
/// <param name="Min">下限（%、この値を含む）。<see langword="null"/> の場合は下限なし。</param>
/// <param name="Max">上限（%、この値を含む）。<see langword="null"/> の場合は上限なし。</param>
public sealed record ProgressRangeFilter(int? Min, int? Max)
{
    /// <summary>進捗率が条件に一致するかどうかを返す。</summary>
    /// <param name="progress">対象の進捗率（%）。</param>
    /// <returns>一致する場合は <see langword="true"/>。</returns>
    public bool Matches(int progress)
        => (Min is null || progress >= Min) && (Max is null || progress <= Max);
}
