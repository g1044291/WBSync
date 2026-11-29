namespace WBSync.Models;

/// <summary>予実推移グラフの1日分の日別実績のうち、担当者1人分の内訳。</summary>
/// <param name="AssigneeId">実績記録時点の担当者ID（<c>work_logs.assignee_id</c>）。担当者が未設定の場合は <see langword="null"/>。</param>
/// <param name="PersonDays">その担当者がその日に記録した実績の合計（人日）。</param>
/// <remarks>DB非対応の画面専用モデルだが、Blazor コンポーネントのパラメーター（public 必須）として渡すため public とする。</remarks>
public sealed record DailyActualSegment(int? AssigneeId, double PersonDays);
