namespace WBSync.Models;

/// <summary>ガントバーのドラッグ中・ドロップ時にページへ渡す情報。</summary>
/// <param name="TaskId">ドラッグ対象のタスクID。</param>
/// <param name="DeltaDays">ドラッグ開始位置からの移動日数（右が正、左が負）。</param>
public sealed record GanttBarDragArgs(int TaskId, int DeltaDays);
