namespace WBSync.Models;

/// <summary>ガントバーのドラッグ中に、バーの下へ表示する吹き出しの内容。</summary>
/// <param name="TaskId">ドラッグ対象のタスクID。</param>
/// <param name="Period">移動後の期間（"6/18〜6/24" 形式）。</param>
/// <param name="Notes">補足の文言（担当者の予定の重複、後続タスクの移動など）。</param>
public sealed record GanttBarDragTip(int TaskId, string Period, IReadOnlyList<string> Notes);
