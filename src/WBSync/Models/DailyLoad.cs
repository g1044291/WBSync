namespace WBSync.Models;

/// <summary>ガントチャート下部の「日ごとの負荷」に表示する1日分の積み上げ。</summary>
/// <param name="Date">対象日付。</param>
/// <param name="Segments">下から順に積む区画（1区画＝1人日）。割り当てがない日は空。</param>
/// <param name="Tooltip">マウスを重ねたときに表示する担当者ごとの内訳。</param>
public sealed record DailyLoad(DateOnly Date, IReadOnlyList<DailyLoadSegment> Segments, string Tooltip);

/// <summary>「日ごとの負荷」の1区画（1人日）。</summary>
/// <param name="Color">担当者の表示色（CSS のカラー値）。</param>
/// <param name="IsOver">担当者1人につき1日1人日を超えた分かどうか。</param>
public sealed record DailyLoadSegment(string Color, bool IsOver);
