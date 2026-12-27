using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Helpers;

/// <summary>ガントチャートの列ビルドとピクセルオフセット計算ユーティリティ。</summary>
internal static class GanttChartLayoutHelper
{
    /// <summary>タスク行の高さ（px、境界線を含む）。CSS の --gantt-row-height も GanttView がこの値から設定する。</summary>
    internal const int TaskRowHeight = 36;

    /// <summary>プロジェクト見出し行の高さ（px、境界線を含む）。CSS の --gantt-group-row-height も GanttView がこの値から設定する。</summary>
    internal const int ProjectHeaderRowHeight = 32;

    /// <summary>指定スケールに応じてチャート列一覧を構築する。</summary>
    /// <param name="scale">チャートのスケール。</param>
    /// <param name="chartStart">チャート表示開始日。</param>
    /// <param name="chartEnd">チャート表示終了日。</param>
    /// <param name="globalHolidays">祝日セット。</param>
    internal static List<ChartColumn> BuildColumns(
        ChartScale scale, DateOnly chartStart, DateOnly chartEnd,
        HashSet<DateOnly> globalHolidays) => scale switch
    {
        ChartScale.Day => BuildDayColumns(chartStart, chartEnd, globalHolidays),
        ChartScale.Week => BuildWeekColumns(chartStart, chartEnd),
        ChartScale.Month => BuildMonthColumns(chartStart, chartEnd),
        _ => []
    };

    /// <summary>日単位のチャート列一覧を構築する。</summary>
    /// <param name="chartStart">チャート表示開始日。</param>
    /// <param name="chartEnd">チャート表示終了日。</param>
    /// <param name="globalHolidays">祝日セット。</param>
    private static List<ChartColumn> BuildDayColumns(
        DateOnly chartStart, DateOnly chartEnd, HashSet<DateOnly> globalHolidays)
    {
        var cols = new List<ChartColumn>();
        for (var d = chartStart; d <= chartEnd; d = d.AddDays(1))
        {
            var isWeekend = d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday;
            var isHoliday = globalHolidays.Contains(d);
            cols.Add(new ChartColumn(d.ToString("M/d"), d, isWeekend, isHoliday));
        }
        return cols;
    }

    /// <summary>週単位のチャート列一覧を構築する。</summary>
    /// <param name="chartStart">チャート表示開始日。</param>
    /// <param name="chartEnd">チャート表示終了日。</param>
    private static List<ChartColumn> BuildWeekColumns(DateOnly chartStart, DateOnly chartEnd)
    {
        var cols = new List<ChartColumn>();
        var weekStart = chartStart;
        while (weekStart.DayOfWeek != DayOfWeek.Monday)
            weekStart = weekStart.AddDays(-1);

        for (var d = weekStart; d <= chartEnd; d = d.AddDays(7))
        {
            var weekEnd = d.AddDays(6);
            cols.Add(new ChartColumn($"{d:M/d}〜{weekEnd:M/d}", d, false));
        }
        return cols;
    }

    /// <summary>月単位のチャート列一覧を構築する。</summary>
    /// <param name="chartStart">チャート表示開始日。</param>
    /// <param name="chartEnd">チャート表示終了日。</param>
    private static List<ChartColumn> BuildMonthColumns(DateOnly chartStart, DateOnly chartEnd)
    {
        var cols = new List<ChartColumn>();
        var monthStart = new DateOnly(chartStart.Year, chartStart.Month, 1);
        var chartEndMonth = new DateOnly(chartEnd.Year, chartEnd.Month, 1);

        for (var d = monthStart; d <= chartEndMonth; d = d.AddMonths(1))
            cols.Add(new ChartColumn($"{d:M月}", d, false));

        return cols;
    }

    #region 時間軸ヘッダー

    /// <summary>
    /// 時間軸ヘッダー上段のセル一覧を構築する。日・週スケールでは列の日付（週は開始日）の年月、
    /// 月スケールでは年が同じ連続する列を1つのセルにまとめる。
    /// </summary>
    /// <param name="scale">チャートのスケール。</param>
    /// <param name="columns">タイムラインの列一覧（表示順）。</param>
    /// <returns>上段のセル一覧（表示順）。列がない場合は空。</returns>
    internal static List<ChartHeaderGroup> BuildHeaderGroups(ChartScale scale, IReadOnlyList<ChartColumn> columns)
    {
        var groups = new List<ChartHeaderGroup>();
        string? label = null;
        var count = 0;
        var hasStartLine = false;
        foreach (var col in columns)
        {
            var current = GetHeaderGroupLabel(scale, col.Date);
            if (current != label)
            {
                if (label is not null) groups.Add(new ChartHeaderGroup(label, count, hasStartLine));
                label = current;
                count = 0;
                hasStartLine = IsHeaderGroupStart(scale, col);
            }
            count++;
        }
        if (label is not null) groups.Add(new ChartHeaderGroup(label, count, hasStartLine));
        return groups;
    }

    /// <summary>時間軸ヘッダー上段のラベルを返す。</summary>
    /// <param name="scale">チャートのスケール。</param>
    /// <param name="date">列の日付（週スケールは週の開始日、月スケールは月初）。</param>
    /// <returns>日・週スケールは "yyyy年M月"、月スケールは "yyyy年"。</returns>
    private static string GetHeaderGroupLabel(ChartScale scale, DateOnly date)
        => scale == ChartScale.Month ? $"{date.Year}年" : $"{date.Year}年{date.Month}月";

    /// <summary>
    /// 指定列が時間軸ヘッダー上段のセルの先頭列（日・週スケールは月の最初の列、月スケールは1月）かどうかを返す。
    /// タイムラインのグリッド線を濃くする位置の判定に使う。
    /// </summary>
    /// <param name="scale">チャートのスケール。</param>
    /// <param name="col">対象チャート列。</param>
    /// <returns>上段のセルの先頭列なら <see langword="true"/>。</returns>
    internal static bool IsHeaderGroupStart(ChartScale scale, ChartColumn col) => scale switch
    {
        ChartScale.Day => col.Date.Day == 1,
        ChartScale.Week => col.Date.Day <= 7,
        ChartScale.Month => col.Date.Month == 1,
        _ => false
    };

    /// <summary>時間軸ヘッダー下段のラベルを返す。日スケールは年月を上段に出すため日だけにする。</summary>
    /// <param name="scale">チャートのスケール。</param>
    /// <param name="col">対象チャート列。</param>
    /// <returns>日スケールは日（"6"）、週・月スケールは列のラベル（"9/7〜9/13"、"9月"）。</returns>
    internal static string GetColumnHeaderLabel(ChartScale scale, ChartColumn col)
        => scale == ChartScale.Day ? col.Date.Day.ToString() : col.Label;

    #endregion

    /// <summary>指定日のチャート左端からのピクセルオフセットを返す。</summary>
    /// <param name="scale">チャートのスケール。</param>
    /// <param name="chartStart">チャート表示開始日。</param>
    /// <param name="date">対象日付。</param>
    internal static double GetPixelOffset(ChartScale scale, DateOnly chartStart, DateOnly date) => scale switch
    {
        ChartScale.Day => (date.DayNumber - chartStart.DayNumber) * GetColumnWidth(ChartScale.Day),
        ChartScale.Week => (date.DayNumber - GetWeekStart(chartStart).DayNumber) * (GetColumnWidth(ChartScale.Week) / 7.0),
        ChartScale.Month => GetMonthPixelOffset(chartStart, date),
        _ => 0
    };

    /// <summary>月表示スケールにおける、指定日のチャート左端からのピクセルオフセットを返す。</summary>
    /// <param name="chartStart">チャート表示開始日。</param>
    /// <param name="date">対象日付。</param>
    private static double GetMonthPixelOffset(DateOnly chartStart, DateOnly date)
    {
        var monthWidth = GetColumnWidth(ChartScale.Month);
        var months = (date.Year - chartStart.Year) * 12 + (date.Month - chartStart.Month);
        return months * monthWidth + (date.Day - 1) * (monthWidth / DateTime.DaysInMonth(date.Year, date.Month));
    }

    /// <summary>
    /// 指定スケールにおける1列分のピクセル幅を返す。列幅の定義はここだけにあり、
    /// CSS の列幅（--gantt-col-width）も GanttView がこの値から設定する。
    /// </summary>
    /// <param name="scale">チャートのスケール。</param>
    /// <returns>1列分の幅（px）。</returns>
    internal static double GetColumnWidth(ChartScale scale) => scale switch
    {
        ChartScale.Day => 32.0,
        ChartScale.Week => 80.0,
        ChartScale.Month => 90.0,
        _ => 32.0
    };

    /// <summary>指定列が今日を含むかどうかを返す。</summary>
    /// <param name="scale">チャートのスケール。</param>
    /// <param name="col">対象チャート列。</param>
    /// <param name="today">今日の日付。</param>
    /// <returns>今日を含む列なら <see langword="true"/>。</returns>
    internal static bool IsTodayColumn(ChartScale scale, ChartColumn col, DateOnly today) => scale switch
    {
        ChartScale.Day => col.Date == today,
        ChartScale.Week => col.Date <= today && today < col.Date.AddDays(7),
        ChartScale.Month => col.Date.Year == today.Year && col.Date.Month == today.Month,
        _ => false
    };

    /// <summary>チャート列（ヘッダー・セル共通）に適用する背景色の CSS クラス名を返す。</summary>
    /// <param name="scale">チャートのスケール。</param>
    /// <param name="col">対象チャート列。</param>
    /// <param name="today">今日の日付。</param>
    /// <param name="personalHolidays">行の担当者の個人休日。個人休日を色分けしない場合は <see langword="null"/>。日スケールでのみ使う。</param>
    /// <returns>週末・祝日は "col-weekend"、個人休日は "col-personal-holiday"。今日を含む列は、これに "col-today" を加える。いずれでもない場合は空文字。</returns>
    internal static string GetColumnCssClass(
        ChartScale scale, ChartColumn col, DateOnly today, IReadOnlySet<DateOnly>? personalHolidays = null)
    {
        var holidayClass = string.Empty;
        if (col.IsWeekend || col.IsHoliday)
            holidayClass = "col-weekend";
        else if (scale == ChartScale.Day && personalHolidays is not null && personalHolidays.Contains(col.Date))
            holidayClass = "col-personal-holiday";

        if (!IsTodayColumn(scale, col, today)) return holidayClass;
        return holidayClass.Length == 0 ? "col-today" : $"col-today {holidayClass}";
    }

    /// <summary>
    /// 行のタイムラインで要素として描く列（背景色の付く列・月の境目の列）の一覧を返す。
    /// それ以外の列は区切り線を背景で描くため含めない。
    /// </summary>
    /// <param name="scale">チャートのスケール。</param>
    /// <param name="columns">タイムラインの列一覧（表示順）。</param>
    /// <param name="today">今日の日付。</param>
    /// <param name="personalHolidays">行の担当者の個人休日。個人休日を色分けしない場合は <see langword="null"/>。日スケールでのみ使う。</param>
    /// <returns>要素として描く列の一覧（表示順）。</returns>
    internal static List<TimelineColumnMark> BuildTimelineColumnMarks(
        ChartScale scale, IReadOnlyList<ChartColumn> columns, DateOnly today, IReadOnlySet<DateOnly>? personalHolidays = null)
    {
        var marks = new List<TimelineColumnMark>();
        for (var i = 0; i < columns.Count; i++)
        {
            var col = columns[i];
            var cssClass = GetColumnCssClass(scale, col, today, personalHolidays);
            if (IsHeaderGroupStart(scale, col))
                cssClass = cssClass.Length == 0 ? "col-group-start" : cssClass + " col-group-start";
            if (cssClass.Length > 0)
                marks.Add(new TimelineColumnMark(i, cssClass));
        }
        return marks;
    }

    /// <summary>タスクバーの CSS インラインスタイル（left・width）を返す。</summary>
    /// <param name="scale">チャートのスケール。</param>
    /// <param name="chartStart">チャート表示開始日。</param>
    /// <param name="start">バーの開始日。未設定の場合は <see langword="null"/>。</param>
    /// <param name="end">バーの終了日。未設定の場合は <see langword="null"/>。</param>
    /// <returns>インラインスタイル。日付が未設定・逆転していて描画できない場合は <see langword="null"/>。</returns>
    internal static string? GetBarStyle(ChartScale scale, DateOnly chartStart, DateOnly? start, DateOnly? end)
    {
        if (start is not { } s || end is not { } e) return null;
        if (s > e) return null;

        var left = GetPixelOffset(scale, chartStart, s);
        var width = GetPixelOffset(scale, chartStart, e.AddDays(1)) - left;
        if (width <= 0) return null;

        return FormattableString.Invariant($"left:{left:F1}px;width:{width:F1}px");
    }

    /// <summary>
    /// 指定日の1日分の幅の中央の、チャート左端からのピクセルオフセットを返す。
    /// マイルストーンの縦線・◆マークの位置に使う（どのスケールでもその日の中央に置く）。
    /// </summary>
    /// <param name="scale">チャートのスケール。</param>
    /// <param name="chartStart">チャート表示開始日。</param>
    /// <param name="date">対象日付。</param>
    /// <returns>その日の中央のピクセルオフセット。</returns>
    internal static double GetDateCenterOffset(ChartScale scale, DateOnly chartStart, DateOnly date)
        => (GetPixelOffset(scale, chartStart, date) + GetPixelOffset(scale, chartStart, date.AddDays(1))) / 2;

    /// <summary>
    /// タイムライン上の1日あたりの平均の幅（px）を返す。バーのドラッグ量を日数に換算するのに使う。
    /// </summary>
    /// <param name="scale">チャートのスケール。</param>
    /// <returns>1日あたりの幅（px）。月スケールは1か月を平均日数で割った値。</returns>
    internal static double GetPixelsPerDay(ChartScale scale) => scale switch
    {
        ChartScale.Week => GetColumnWidth(scale) / 7.0,
        ChartScale.Month => GetColumnWidth(scale) / 30.44,
        _ => GetColumnWidth(scale)
    };

    /// <summary>
    /// 表示中のタスク同士の依存線（先行タスクの終了位置から後続タスクの開始位置まで）の SVG パスを構築する。
    /// </summary>
    /// <param name="scale">チャートのスケール。</param>
    /// <param name="chartStart">チャート表示開始日。</param>
    /// <param name="rows">表示する行の一覧（表示順）。</param>
    /// <returns>SVG の path 要素の d 属性値。先行・後続のどちらかが非表示・日付未設定の依存は含めない。</returns>
    internal static List<string> BuildDependencyPaths(ChartScale scale, DateOnly chartStart, IReadOnlyList<GanttRowItem> rows)
    {
        // 線の縦位置は行の中央。親タスクのバーは期間だけを表すため、線は末端タスク同士にだけ引く
        var bars = new Dictionary<int, (WbsTask Task, double Left, double Right, int Y)>();
        var top = 0;
        foreach (var row in rows)
        {
            if (row is GanttTaskRowItem { Node: { HasChildren: false } node }
                && node.Task is { StartDate: { } start, EndDate: { } end } && start <= end)
            {
                bars[node.Task.Id] = (node.Task,
                    GetPixelOffset(scale, chartStart, start),
                    GetPixelOffset(scale, chartStart, end.AddDays(1)),
                    top + TaskRowHeight / 2);
            }
            top += row is GanttGroupRowItem { Kind: GanttGroupRowKind.ProjectHeader } ? ProjectHeaderRowHeight : TaskRowHeight;
        }

        var paths = new List<string>();
        foreach (var bar in bars.Values)
        {
            if (bar.Task.PredecessorId is not { } predecessorId || !bars.TryGetValue(predecessorId, out var pred)) continue;
            var middle = bar.Left > pred.Right ? (pred.Right + bar.Left) / 2 : pred.Right;
            paths.Add(FormattableString.Invariant($"M{pred.Right:F1} {pred.Y}H{middle:F1}V{bar.Y}H{bar.Left:F1}"));
        }
        return paths;
    }

    /// <summary>指定日を含む週の月曜日を返す。</summary>
    /// <param name="date">起点の日付。</param>
    internal static DateOnly GetWeekStart(DateOnly date)
    {
        var d = date;
        while (d.DayOfWeek != DayOfWeek.Monday)
            d = d.AddDays(-1);
        return d;
    }
}
