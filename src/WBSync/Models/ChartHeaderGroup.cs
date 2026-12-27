namespace WBSync.Models;

/// <summary>
/// ガントチャートの時間軸ヘッダー上段のセル。連続する複数のタイムライン列を1つにまとめる
/// （日・週スケールでは年月、月スケールでは年）。
/// </summary>
/// <param name="Label">表示ラベル（例: "2026年9月"、"2026年"）。</param>
/// <param name="ColumnCount">まとめるタイムライン列の数。</param>
/// <param name="HasStartLine">セルの左端に区切り線を引くか。先頭列が月（月スケールは年）の最初の列でない場合（チャートが月の途中から始まる場合）は引かない。</param>
internal record ChartHeaderGroup(string Label, int ColumnCount, bool HasStartLine);
