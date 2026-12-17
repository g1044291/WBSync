namespace WBSync.Enums;

/// <summary>プロジェクトのステータス。</summary>
/// <remarks>DB には <see cref="ProjectStatusExtensions.ToDisplayName"/> の日本語文字列で保存する。</remarks>
public enum ProjectStatus
{
    /// <summary>未着手。新規作成時の初期値。</summary>
    NotStarted,

    /// <summary>進行中。いずれかのタスクに実績が初めて記録されたとき、または完了から再開したときに設定される。</summary>
    InProgress,

    /// <summary>完了。手動操作でのみ設定される。</summary>
    Completed,
}

/// <summary><see cref="ProjectStatus"/> の拡張メソッド。</summary>
public static class ProjectStatusExtensions
{
    /// <summary>ステータスの表示名（DB 保存値と同じ日本語文字列）を取得する。</summary>
    /// <param name="status">ステータス。</param>
    /// <returns>表示名（未着手 / 進行中 / 完了）。</returns>
    public static string ToDisplayName(this ProjectStatus status) => status switch
    {
        ProjectStatus.NotStarted => "未着手",
        ProjectStatus.InProgress => "進行中",
        ProjectStatus.Completed => "完了",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };

    /// <summary>表示名（DB 保存値）からステータスを取得する。</summary>
    /// <param name="displayName">表示名（未着手 / 進行中 / 完了）。</param>
    /// <returns>対応するステータス。</returns>
    /// <exception cref="ArgumentException">未知の表示名が指定された場合。</exception>
    public static ProjectStatus FromDisplayName(string displayName) => displayName switch
    {
        "未着手" => ProjectStatus.NotStarted,
        "進行中" => ProjectStatus.InProgress,
        "完了" => ProjectStatus.Completed,
        _ => throw new ArgumentException($"未知のプロジェクトステータスです: {displayName}", nameof(displayName)),
    };
}
