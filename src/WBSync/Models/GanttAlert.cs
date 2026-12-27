namespace WBSync.Models;

/// <summary>ガントチャート画面の「要対応」に表示する1件。</summary>
/// <param name="Title">見出し（タスク名など）。</param>
/// <param name="Note">補足（担当者・超過日数・重複する日付など）。</param>
public sealed record GanttAlert(string Title, string Note);
