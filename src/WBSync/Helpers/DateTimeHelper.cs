namespace WBSync.Helpers;

/// <summary>日時に関するユーティリティ。</summary>
internal static class DateTimeHelper
{
    /// <summary>現在時刻を秒単位に切り捨てて返す。</summary>
    /// <returns>秒未満を切り捨てた現在時刻（DB の保存精度に合わせる）。</returns>
    internal static DateTime Now()
    {
        var now = DateTime.Now;
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));
    }
}
