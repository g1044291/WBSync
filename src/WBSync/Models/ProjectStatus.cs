namespace WBSync.Models;

/// <summary>プロジェクトのステータス値（<see cref="Project.Status"/> に保存する文字列）。</summary>
public static class ProjectStatus
{
    /// <summary>未着手。新規作成時の初期値。</summary>
    public const string NotStarted = "未着手";

    /// <summary>進行中。いずれかのタスクに実績が初めて記録されたとき、または完了から再開したときに設定される。</summary>
    public const string InProgress = "進行中";

    /// <summary>完了。手動操作でのみ設定される。</summary>
    public const string Completed = "完了";
}
