namespace WBSync.Models;

/// <summary>
/// ガントチャートの行のタイムラインで、要素として描く列（今日・土日祝・個人休日の色分け、月の境目の区切り線）。
/// それ以外の列は区切り線を背景で描くため要素を作らない。
/// </summary>
/// <param name="Index">列の位置（0 始まり）。</param>
/// <param name="CssClass">列に適用する CSS クラス名。</param>
internal sealed record TimelineColumnMark(int Index, string CssClass);
