namespace WBSync.Models;

/// <summary>稼働時間カレンダーの1行（担当者1人分）。</summary>
/// <param name="Key">行を識別するキー。プロジェクト単位の表示では担当者ID、横断表示では担当者名。</param>
/// <param name="Name">担当者名。</param>
/// <param name="MinutesByDate">日付ごとの実績（分）の合計。記録がない日は含まない。</param>
public sealed record WorkloadCalendarRow(object Key, string Name, IReadOnlyDictionary<DateOnly, int> MinutesByDate);
