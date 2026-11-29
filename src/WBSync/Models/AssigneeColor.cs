namespace WBSync.Models;

/// <summary>ダッシュボードで担当者を色分け表示するための、担当者と表示色の対応。</summary>
/// <param name="AssigneeId">担当者ID。担当者が未設定・削除済みの実績をまとめる項目は <see langword="null"/>。</param>
/// <param name="Name">凡例に表示する名前。</param>
/// <param name="Color">表示色（CSS のカラー値）。</param>
/// <remarks>DB非対応の画面専用モデルだが、Blazor コンポーネントのパラメーター（public 必須）として渡すため public とする。</remarks>
public sealed record AssigneeColor(int? AssigneeId, string Name, string Color);
