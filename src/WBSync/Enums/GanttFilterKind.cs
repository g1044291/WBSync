namespace WBSync.Enums;

/// <summary>ガントチャートの列見出しから指定する絞り込みの種類。</summary>
public enum GanttFilterKind
{
    /// <summary>タスク名。</summary>
    TaskName,

    /// <summary>タグ。タスク名列のフィルター内で指定する。</summary>
    Tag,

    /// <summary>進捗率。</summary>
    Progress,

    /// <summary>担当者。</summary>
    Assignee,

    /// <summary>開始日。</summary>
    StartDate,

    /// <summary>終了日。</summary>
    EndDate,

    /// <summary>ステータス。</summary>
    Status,
}

/// <summary><see cref="GanttFilterKind"/> の拡張メソッド。</summary>
public static class GanttFilterKindExtensions
{
    /// <summary>絞り込み中の条件を並べる順序の一覧。</summary>
    public static IReadOnlyList<GanttFilterKind> All { get; } = Enum.GetValues<GanttFilterKind>();

    /// <summary>絞り込みの種類の表示名を取得する。</summary>
    /// <param name="kind">絞り込みの種類。</param>
    /// <returns>表示名。</returns>
    public static string ToDisplayName(this GanttFilterKind kind) => kind switch
    {
        GanttFilterKind.TaskName => "タスク名",
        GanttFilterKind.Tag => "タグ",
        GanttFilterKind.Progress => "進捗",
        GanttFilterKind.Assignee => "担当者",
        GanttFilterKind.StartDate => "開始日",
        GanttFilterKind.EndDate => "終了日",
        GanttFilterKind.Status => "ステータス",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}
