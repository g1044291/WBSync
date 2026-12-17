namespace WBSync.Models;

/// <summary>ガントチャートのタスク行で右クリックされたときに、ページへ通知する内容。</summary>
/// <param name="Node">右クリックされたタスクノード。</param>
/// <param name="ClientX">右クリック位置のX座標（ビューポート基準、px）。</param>
/// <param name="ClientY">右クリック位置のY座標（ビューポート基準、px）。</param>
public sealed record GanttRowContextMenuArgs(TaskNode Node, double ClientX, double ClientY);
