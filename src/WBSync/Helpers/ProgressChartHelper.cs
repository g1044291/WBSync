using WBSync.Models;

namespace WBSync.Helpers;

/// <summary>ダッシュボードの予実推移グラフ（日別実績・累積予定・累積実績・完了予測）のデータを算出するユーティリティ。</summary>
internal static class ProgressChartHelper
{
    /// <summary>
    /// プロジェクトの予実推移グラフの日別データ点を算出する。
    /// 累積予定は、予定工数と開始日・終了日が設定された各リーフタスクの予定工数を、期間内の稼働日（担当者の個人休日を考慮）に均等配分して日ごとに累積した値。
    /// 累積実績は日別実績の累積で、今日（今日より後の実績がある場合はその最終日）まで描画する。
    /// 完了予測は、累積実績線の終端を起点に、予測総工数（各リーフタスクの実績予測の合計）へ向けて、
    /// 起点の翌日〜予定の最終終了日の稼働日（全体休日のみ考慮）に残りを均等に積み上げた値。
    /// 予定の最終終了日を過ぎている場合は、起点の翌稼働日に予測総工数へ到達させる。
    /// </summary>
    /// <param name="allTasks">プロジェクト内の全タスク。</param>
    /// <param name="allWorkLogs">プロジェクト内の全実績ログ。</param>
    /// <param name="globalHolidays">全体休日の日付セット。</param>
    /// <param name="assigneeHolidays">担当者IDをキーとした個人休日の日付セット。</param>
    /// <param name="today">今日の日付。</param>
    /// <returns>
    /// 横軸の開始日〜終了日の1日ごとのデータ点。開始日はリーフタスクの最小開始日と最初の実績日の早い方、
    /// 終了日はリーフタスクの最大終了日・最後の実績日・今日・完了予測の到達日のうち最も遅い日。
    /// 期間が設定されたリーフタスクも実績も1件もない場合は空リスト。
    /// </returns>
    internal static List<ProgressChartPoint> BuildPoints(
        List<WbsTask> allTasks,
        List<WorkLog> allWorkLogs,
        IReadOnlySet<DateOnly> globalHolidays,
        IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> assigneeHolidays,
        DateOnly today)
    {
        var leafTasks = TaskTreeHelper.GetAllLeafNodes(TaskTreeHelper.BuildTree(allTasks)).Select(n => n.Task).ToList();
        var noPersonalHolidays = new Dictionary<int, IReadOnlySet<DateOnly>>();

        var plannedByDate = BuildPlannedByDate(leafTasks, globalHolidays, assigneeHolidays);

        var datedLogs = allWorkLogs
            .Select(w => (Log: w, Date: DateOnly.TryParse(w.Date, out var d) ? d : (DateOnly?)null))
            .Where(x => x.Date.HasValue)
            .Select(x => (x.Log, Date: x.Date!.Value))
            .ToList();
        var dailyActualByDate = datedLogs
            .GroupBy(x => x.Date)
            .ToDictionary(g => g.Key, g => PersonDayHelper.ToPersonDays(g.Sum(x => x.Log.Minutes)));
        var dailyActualByAssignee = datedLogs
            .GroupBy(x => x.Date)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<DailyActualSegment>)g
                    .GroupBy(x => x.Log.AssigneeId)
                    .Select(a => new DailyActualSegment(a.Key, PersonDayHelper.ToPersonDays(a.Sum(x => x.Log.Minutes))))
                    .Where(s => s.PersonDays > 0)
                    .ToList());
        var actualByTaskId = datedLogs
            .GroupBy(x => x.Log.TaskId)
            .ToDictionary(g => g.Key, g => PersonDayHelper.ToPersonDays(g.Sum(x => x.Log.Minutes)));

        var taskDates = leafTasks
            .SelectMany(t => new[] { ParseDate(t.StartDate), ParseDate(t.EndDate) })
            .Where(d => d.HasValue)
            .Select(d => d!.Value)
            .ToList();
        if (taskDates.Count == 0 && dailyActualByDate.Count == 0) return [];

        var planEnd = taskDates.Count > 0 ? taskDates.Max() : (DateOnly?)null;
        var lastLogDate = dailyActualByDate.Count > 0 ? dailyActualByDate.Keys.Max() : (DateOnly?)null;
        var axisStart = taskDates.Concat(dailyActualByDate.Keys).Min();

        var hasActual = dailyActualByDate.Count > 0;
        var actualEnd = lastLogDate is { } last && last > today ? last : today;
        var totalActual = dailyActualByDate.Values.Sum();

        var forecastTotal = Math.Max(leafTasks.Sum(t => CalcForecastWorkDays(t, actualByTaskId.GetValueOrDefault(t.Id))), totalActual);
        var hasForecast = forecastTotal > 0;
        var forecastIncByDate = new Dictionary<DateOnly, double>();
        var forecastEnd = actualEnd;
        if (hasForecast && forecastTotal > totalActual)
        {
            var remainingWorkdays = new List<DateOnly>();
            if (planEnd is { } pe)
                for (var d = actualEnd.AddDays(1); d <= pe; d = d.AddDays(1))
                    if (!WorkdayHelper.IsHoliday(d, globalHolidays, noPersonalHolidays))
                        remainingWorkdays.Add(d);
            if (remainingWorkdays.Count == 0)
                remainingWorkdays.Add(WorkdayHelper.GetNextWorkday(actualEnd.AddDays(1), globalHolidays, noPersonalHolidays));

            var inc = (forecastTotal - totalActual) / remainingWorkdays.Count;
            foreach (var d in remainingWorkdays) forecastIncByDate[d] = inc;
            forecastEnd = remainingWorkdays[^1];
        }

        var axisEnd = new[] { planEnd, lastLogDate, hasActual || hasForecast ? actualEnd : null, hasForecast ? forecastEnd : null }
            .Where(d => d.HasValue)
            .Select(d => d!.Value)
            .Max();
        if (axisEnd < axisStart) axisEnd = axisStart;

        var hasPlanned = plannedByDate.Count > 0;
        var points = new List<ProgressChartPoint>();
        double cumPlanned = 0, cumActual = 0, forecast = totalActual;
        for (var d = axisStart; d <= axisEnd; d = d.AddDays(1))
        {
            var daily = dailyActualByDate.GetValueOrDefault(d);
            cumPlanned += plannedByDate.GetValueOrDefault(d);
            cumActual += daily;
            forecast += forecastIncByDate.GetValueOrDefault(d);
            points.Add(new ProgressChartPoint(
                d,
                daily,
                hasPlanned ? cumPlanned : null,
                hasActual && d <= actualEnd ? cumActual : null,
                hasForecast && d >= actualEnd ? forecast : null,
                dailyActualByAssignee.GetValueOrDefault(d) ?? []));
        }

        return points;
    }

    /// <summary>
    /// 全期間のデータ点を集計期間で絞り込み、累積系列を期間開始日から0で積み上げ直したデータ点を返す。
    /// 累積予定は期間開始日の前日時点の累積予定、累積実績は期間開始日より前の日別実績の合計を差し引く。
    /// 完了予測は累積実績の続きとして描画するため累積実績と同じ値を差し引く。
    /// ただし期間開始日の前日がすでに完了予測の描画範囲（今日以降）にある場合は、その日の完了予測の値を差し引く。
    /// 日別実績は日ごとの値のためそのまま返す。
    /// </summary>
    /// <param name="points"><see cref="BuildPoints"/> で算出した全期間のデータ点（日付昇順・1日ごと）。</param>
    /// <param name="periodStart">集計期間の開始日。<see langword="null"/> の場合は下限なし（横軸の開始日から）。</param>
    /// <param name="periodEnd">集計期間の終了日。<see langword="null"/> の場合は上限なし（横軸の終了日まで）。</param>
    /// <returns>
    /// 集計期間内のデータ点。期間が未指定の場合は <paramref name="points"/> をそのまま返す。
    /// 横軸の範囲と集計期間が重ならない場合は空リスト。
    /// </returns>
    internal static List<ProgressChartPoint> FilterByPeriod(
        List<ProgressChartPoint> points,
        DateOnly? periodStart,
        DateOnly? periodEnd)
    {
        if (periodStart is null && periodEnd is null) return points;

        var before = periodStart is { } ps ? points.Where(p => p.Date < ps).ToList() : [];
        var previous = before.Count > 0 ? before[^1] : null;
        var plannedBase = previous?.CumulativePlanned ?? 0;
        var actualBase = before.Sum(p => p.DailyActual);
        var forecastBase = previous?.Forecast ?? actualBase;

        return points
            .Where(p => (periodStart is null || p.Date >= periodStart) && (periodEnd is null || p.Date <= periodEnd))
            .Select(p => p with
            {
                CumulativePlanned = Rebase(p.CumulativePlanned, plannedBase),
                CumulativeActual = Rebase(p.CumulativeActual, actualBase),
                Forecast = Rebase(p.Forecast, forecastBase),
            })
            .ToList();
    }

    /// <summary>累積値から基準値を差し引く。浮動小数点の誤差で負にならないよう0未満は0とする。</summary>
    /// <param name="value">累積値。値がない（描画範囲外の）場合は <see langword="null"/>。</param>
    /// <param name="baseValue">差し引く基準値。</param>
    /// <returns>差し引いた値。<paramref name="value"/> が <see langword="null"/> の場合は <see langword="null"/>。</returns>
    private static double? Rebase(double? value, double baseValue)
        => value is { } v ? Math.Max(v - baseValue, 0) : null;

    /// <summary>
    /// 各リーフタスクの予定工数を、開始日〜終了日の稼働日（担当者の個人休日を考慮）に均等配分した日別予定工数を算出する。
    /// 予定工数が未設定または0以下、開始日・終了日のいずれかが未設定、または終了日が開始日より前のタスクは配分しない。
    /// 期間内に稼働日が1日もない場合は開始日に全量を配分する。
    /// </summary>
    /// <param name="leafTasks">リーフタスクの一覧。</param>
    /// <param name="globalHolidays">全体休日の日付セット。</param>
    /// <param name="assigneeHolidays">担当者IDをキーとした個人休日の日付セット。</param>
    /// <returns>日付をキーとした予定工数（人日）の配分値。</returns>
    private static Dictionary<DateOnly, double> BuildPlannedByDate(
        List<WbsTask> leafTasks,
        IReadOnlySet<DateOnly> globalHolidays,
        IReadOnlyDictionary<int, IReadOnlySet<DateOnly>> assigneeHolidays)
    {
        var plannedByDate = new Dictionary<DateOnly, double>();
        foreach (var task in leafTasks)
        {
            if (task.PlannedWorkDays is not > 0) continue;
            if (ParseDate(task.StartDate) is not { } start || ParseDate(task.EndDate) is not { } end || end < start) continue;

            var workdays = new List<DateOnly>();
            for (var d = start; d <= end; d = d.AddDays(1))
                if (!WorkdayHelper.IsHoliday(d, globalHolidays, assigneeHolidays, task.AssigneeId))
                    workdays.Add(d);
            if (workdays.Count == 0) workdays.Add(start);

            var perDay = task.PlannedWorkDays.Value / workdays.Count;
            foreach (var d in workdays)
                plannedByDate[d] = plannedByDate.GetValueOrDefault(d) + perDay;
        }
        return plannedByDate;
    }

    /// <summary>
    /// リーフタスク1件の実績予測（完了までに要する総工数の見込み）を算出する。
    /// 進捗率が0より大きい場合は 実績 ÷ 進捗率、0%の場合は予定工数（未設定は0扱い）と実績の大きい方とする。
    /// </summary>
    /// <param name="task">対象のリーフタスク。</param>
    /// <param name="actualPersonDays">タスクの実績合計（人日）。</param>
    /// <returns>実績予測（人日）。</returns>
    private static double CalcForecastWorkDays(WbsTask task, double actualPersonDays)
    {
        var progress = Math.Clamp(task.Progress, 0, 100);
        return progress > 0
            ? actualPersonDays * 100 / progress
            : Math.Max(task.PlannedWorkDays ?? 0, actualPersonDays);
    }

    /// <summary>yyyy-MM-dd 形式の日付文字列を解析する。</summary>
    /// <param name="date">日付文字列。</param>
    /// <returns>解析結果。未設定・解析不可の場合は <see langword="null"/>。</returns>
    private static DateOnly? ParseDate(string? date)
        => DateOnly.TryParse(date, out var d) ? d : null;

    /// <summary>
    /// 値の最大値から、0 を起点とした軸目盛り（間隔は 1・2・5 × 10^n、5本前後）を算出する。
    /// </summary>
    /// <param name="maxValue">軸に描画する値の最大値（人日）。</param>
    /// <returns>0 から昇順の目盛り値。末尾の値が軸の最大値となる（最低でも 0 と1目盛り分の2要素）。</returns>
    internal static List<double> BuildAxisTicks(double maxValue)
    {
        var step = CalcNiceStep(maxValue);
        var axisMax = step * Math.Max(Math.Ceiling(Math.Round(maxValue / step, 6)), 1);
        var ticks = new List<double>();
        for (var tick = 0d; tick <= axisMax + step / 2; tick += step)
            ticks.Add(Math.Round(tick, 6));
        return ticks;
    }

    /// <summary>最大値から軸目盛りの間隔（1・2・5 × 10^n）を算出する。目盛りは5本前後になる。</summary>
    /// <param name="maxValue">描画する値の最大値。</param>
    /// <returns>目盛り間隔（人日）。最大値が0以下の場合は 0.2。</returns>
    private static double CalcNiceStep(double maxValue)
    {
        if (maxValue <= 0) return 0.2;
        var raw = maxValue / 5;
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        var normalized = raw / magnitude;
        var nice = normalized <= 1 ? 1 : normalized <= 2 ? 2 : normalized <= 5 ? 5 : 10;
        return nice * magnitude;
    }
}
