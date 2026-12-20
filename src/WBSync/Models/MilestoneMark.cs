namespace WBSync.Models;

/// <summary>
/// ガントチャートのタイムラインに描くマイルストーン（時間軸ヘッダーの◆マークと名前、行を貫く縦線）。
/// </summary>
/// <param name="Milestone">表示するマイルストーン。</param>
/// <param name="LeftStyle">マイルストーンの日付の中央の位置を表すインラインスタイル（"left:123.0px" 形式）。</param>
/// <param name="Tooltip">マウスを重ねたときに表示する文字列（日付と名前）。</param>
internal sealed record MilestoneMark(Milestone Milestone, string LeftStyle, string Tooltip);
