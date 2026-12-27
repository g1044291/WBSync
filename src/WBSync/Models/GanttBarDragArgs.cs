namespace WBSync.Models;

/// <summary>ガントバーのドラッグ中・ドロップ時にページへ渡す情報。</summary>
/// <param name="TaskId">ドラッグ対象のタスクID。</param>
/// <param name="DeltaDays">ドラッグ開始位置からの移動日数（右が正、左が負）。</param>
/// <param name="ResizesEnd">バーの右端のドラッグ（終了日だけの変更）か。<see langword="false"/> の場合は開始日・終了日をまとめて動かす。</param>
public sealed record GanttBarDragArgs(int TaskId, int DeltaDays, bool ResizesEnd);
