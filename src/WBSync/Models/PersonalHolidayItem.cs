namespace WBSync.Models;

/// <summary>担当者詳細に表示する個人休日1件。プロジェクト内担当者とグローバル担当者の個人休日を同じ部品で扱うための表示専用モデル。</summary>
/// <param name="Id">個人休日ID。追加前の休日の場合は 0。</param>
/// <param name="Date">休日の日付。</param>
/// <param name="Memo">メモ。未入力の場合は <see langword="null"/>。</param>
public sealed record PersonalHolidayItem(int Id, DateOnly Date, string? Memo);
