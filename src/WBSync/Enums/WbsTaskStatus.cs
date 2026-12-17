namespace WBSync.Enums;

/// <summary>タスクのステータス。</summary>
/// <remarks>
/// <see cref="System.Threading.Tasks.TaskStatus"/> との衝突を避けるため <c>WbsTaskStatus</c> とする。
/// DB には <see cref="WbsTaskStatusExtensions.ToDisplayName"/> の日本語文字列で保存する。
/// </remarks>
public enum WbsTaskStatus
{
    /// <summary>未着手。新規作成時の初期値。</summary>
    NotStarted,

    /// <summary>進行中。</summary>
    InProgress,

    /// <summary>完了。</summary>
    Completed,

    /// <summary>保留。</summary>
    OnHold,
}

/// <summary><see cref="WbsTaskStatus"/> の拡張メソッド。</summary>
public static class WbsTaskStatusExtensions
{
    /// <summary>画面の選択肢に並べる順序のステータス一覧。</summary>
    public static IReadOnlyList<WbsTaskStatus> All { get; } =
        [WbsTaskStatus.NotStarted, WbsTaskStatus.InProgress, WbsTaskStatus.Completed, WbsTaskStatus.OnHold];

    /// <summary>ステータスの表示名（DB 保存値と同じ日本語文字列）を取得する。</summary>
    /// <param name="status">ステータス。</param>
    /// <returns>表示名（未着手 / 進行中 / 完了 / 保留）。</returns>
    public static string ToDisplayName(this WbsTaskStatus status) => status switch
    {
        WbsTaskStatus.NotStarted => "未着手",
        WbsTaskStatus.InProgress => "進行中",
        WbsTaskStatus.Completed => "完了",
        WbsTaskStatus.OnHold => "保留",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };

    /// <summary>表示名（DB 保存値）からステータスを取得する。</summary>
    /// <param name="displayName">表示名（未着手 / 進行中 / 完了 / 保留）。</param>
    /// <returns>対応するステータス。</returns>
    /// <exception cref="ArgumentException">未知の表示名が指定された場合。</exception>
    public static WbsTaskStatus FromDisplayName(string displayName) => displayName switch
    {
        "未着手" => WbsTaskStatus.NotStarted,
        "進行中" => WbsTaskStatus.InProgress,
        "完了" => WbsTaskStatus.Completed,
        "保留" => WbsTaskStatus.OnHold,
        _ => throw new ArgumentException($"未知のタスクステータスです: {displayName}", nameof(displayName)),
    };
}
