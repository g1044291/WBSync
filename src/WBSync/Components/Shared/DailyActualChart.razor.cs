using System.Globalization;
using Microsoft.AspNetCore.Components;
using WBSync.Helpers;
using WBSync.Models;

namespace WBSync.Components.Shared;

/// <summary>
/// 日別実績を1日1行の横棒で描画するグラフ。横軸の目盛りは日別実績の最大値のみから算出する。
/// 親要素の高さいっぱいに広がり、収まらない行はグラフ内で縦スクロールする。
/// </summary>
public partial class DailyActualChart
{
    /// <summary>描画する日別データ点（日付昇順・1日ごと）。</summary>
    [Parameter] public List<ProgressChartPoint> Points { get; set; } = [];

    /// <summary>今日の日付。該当する行を強調表示する。</summary>
    [Parameter] public DateOnly Today { get; set; }

    private List<double> _ticks = [];
    private double _axisMax = 1;

    /// <summary>パラメーター変更時に横軸の目盛りを再計算する。</summary>
    protected override void OnParametersSet()
    {
        var maxValue = Points.Select(p => p.DailyActual).DefaultIfEmpty(0).Max();
        _ticks = ProgressChartHelper.BuildAxisTicks(maxValue);
        _axisMax = _ticks[^1];
    }

    /// <summary>値（人日）から横軸上の位置（トラック幅に対する割合）を算出する。</summary>
    /// <param name="value">値（人日）。</param>
    /// <returns>0〜100 の割合（%）。</returns>
    private double Percent(double value) => Math.Clamp(value / _axisMax * 100, 0, 100);

    /// <summary>目盛りラベルの位置揃え用クラスを返す。両端のラベルがトラックからはみ出さないようにする。</summary>
    /// <param name="tick">目盛り値。</param>
    /// <returns>先頭は左揃え、末尾は右揃え、それ以外は中央揃えのクラス名。</returns>
    private string ScaleLabelClass(double tick)
        => tick <= 0 ? "scale-first" : tick >= _axisMax ? "scale-last" : "";

    /// <summary>style 属性値用に数値をカルチャ非依存でフォーマットする。</summary>
    /// <param name="value">数値。</param>
    /// <returns>小数第2位までの文字列。</returns>
    private static string F(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
