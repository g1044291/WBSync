using WBSync.Enums;

namespace WBSync.Models;

/// <summary>ガントチャート（<c>GanttView</c>）に表示する1行。タスク行またはグループ行（見出し・メッセージ）を表す。</summary>
public abstract record GanttRowItem
{
    /// <summary>行を一意に識別するキー。Blazor の <c>@key</c> に使う。</summary>
    public abstract string Key { get; }
}

/// <summary>タスク1件に対応する行。</summary>
/// <param name="Node">対象タスクノード。</param>
public sealed record GanttTaskRowItem(TaskNode Node) : GanttRowItem
{
    /// <summary>行を一意に識別するキー。タスクIDから生成する。</summary>
    public override string Key => $"task-{Node.Task.Id}";
}

/// <summary>プロジェクト見出しや「タスクが登録されていません」等のメッセージを表示する行。</summary>
/// <param name="Id">同じ種別の行の中で一意な識別子（プロジェクトID等）。</param>
/// <param name="Kind">行の種別。</param>
/// <param name="Text">表示する文字列。</param>
public sealed record GanttGroupRowItem(string Id, GanttGroupRowKind Kind, string Text) : GanttRowItem
{
    /// <summary>行を一意に識別するキー。種別と識別子から生成する。</summary>
    public override string Key => $"{Kind}-{Id}";
}
