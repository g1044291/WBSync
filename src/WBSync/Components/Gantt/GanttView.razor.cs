using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using WBSync.Enums;
using WBSync.Helpers;
using WBSync.Models;

namespace WBSync.Components.Gantt;

/// <summary>
/// ガントチャート本体（タスク一覧＋タイムライン）。ガントチャート画面と横断ビューで共通に使う。
/// 1行＝タスク一覧のセル＋タイムラインのセルで構成し、縦横のスクロールを1つのスクロール領域で行う。
/// タスク一覧のセルは <c>position: sticky</c> で左に固定する。
/// </summary>
public partial class GanttView : IAsyncDisposable
{
    /// <summary>
    /// タスク一覧の幅の最大値（px）。最小値はタスク名列の最小幅＋境界線で、JS 側で算出する
    /// （幅に収まらない列は JS が右側から順に非表示にする）。
    /// </summary>
    private const int TaskListMaxWidth = 1200;

    [Inject] private IJSRuntime JS { get; set; } = null!;

    /// <summary>表示する行の一覧（表示順）。</summary>
    [Parameter, EditorRequired] public IReadOnlyList<GanttRowItem> Rows { get; set; } = [];

    /// <summary>タイムラインの列一覧。</summary>
    [Parameter, EditorRequired] public IReadOnlyList<ChartColumn> Columns { get; set; } = [];

    /// <summary>タイムラインのスケール。</summary>
    [Parameter] public ChartScale Scale { get; set; } = ChartScale.Day;

    /// <summary>チャート表示開始日。タスクバーの位置計算の基準。</summary>
    [Parameter] public DateOnly ChartStart { get; set; }

    /// <summary>今日の日付。今日の列の色分けと自動スクロールに使う。</summary>
    [Parameter] public DateOnly Today { get; set; }

    /// <summary>担当者IDから担当者名への対応表。</summary>
    [Parameter] public IReadOnlyDictionary<int, string> AssigneeNames { get; set; } = new Dictionary<int, string>();

    /// <summary>タスクIDごとの付与タグ名。<see langword="null"/> の場合はタグを表示しない。</summary>
    [Parameter] public IReadOnlyDictionary<int, List<string>>? TaskTags { get; set; }

    /// <summary>
    /// 警告（担当者の稼働日重複・期限超過・先行タスクの終了日以前の開始・子タスクの見積工数超過）を表示するか。
    /// </summary>
    [Parameter] public bool ShowWarnings { get; set; }

    /// <summary>同一担当者の別タスクと稼働日が重複しているタスクのIDと重複日数。<see cref="ShowWarnings"/> のときのみ使う。</summary>
    [Parameter] public IReadOnlyDictionary<int, int>? OverlapDays { get; set; }

    /// <summary>先行タスクの終了日以前に開始するタスクのIDと、その先行タスクの情報。<see cref="ShowWarnings"/> のときのみ使う。</summary>
    [Parameter] public IReadOnlyDictionary<int, PredecessorConflict>? PredecessorConflicts { get; set; }

    /// <summary>担当者IDから表示色（CSS のカラー値）への対応表。ない担当者は「担当者なし」の色で表示する。</summary>
    [Parameter] public IReadOnlyDictionary<int, string> AssigneeColors { get; set; } = new Dictionary<int, string>();

    /// <summary>
    /// 「日ごとの負荷」に表示する積み上げ（<see cref="Columns"/> と同じ並び）。日スケールでのみ表示する。
    /// <see langword="null"/> の場合は表示しない。
    /// </summary>
    [Parameter] public IReadOnlyList<DailyLoad>? DailyLoads { get; set; }

    /// <summary>プロジェクトの担当者数。「日ごとの負荷」の上限線（1人1日1人日）の位置に使う。</summary>
    [Parameter] public int AssigneeCount { get; set; }

    /// <summary>ドラッグ中のバーに表示する吹き出し。ドラッグ中でない場合は <see langword="null"/>。</summary>
    [Parameter] public GanttBarDragTip? DragTip { get; set; }

    /// <summary>担当者IDごとの個人休日。<see langword="null"/> の場合は個人休日を色分けしない。</summary>
    [Parameter] public IReadOnlyDictionary<int, IReadOnlySet<DateOnly>>? AssigneeHolidays { get; set; }

    /// <summary>
    /// 編集操作（D&amp;D並び替え・右クリックメニュー・ダブルクリック編集・バーのドラッグ）を有効にするか。
    /// 初回描画時の値で並び替えの可否を決めるため、途中で切り替えない。
    /// </summary>
    [Parameter] public bool Editable { get; set; }

    /// <summary>タスク一覧のセルがダブルクリックされたときに呼ばれる（<see cref="Editable"/> のときのみ）。</summary>
    [Parameter] public EventCallback<TaskNode> OnRowDoubleClick { get; set; }

    /// <summary>タスク一覧のセルが右クリックされたときに呼ばれる（<see cref="Editable"/> のときのみ）。</summary>
    [Parameter] public EventCallback<GanttRowContextMenuArgs> OnRowContextMenu { get; set; }

    /// <summary>展開／折りたたみボタンが押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback<TaskNode> OnToggleExpand { get; set; }

    /// <summary>
    /// D&amp;D並び替えが完了したときに、画面上に表示されている兄弟タスクIDの新しい順序を渡して呼ばれる
    /// （<see cref="Editable"/> のときのみ）。
    /// </summary>
    [Parameter] public EventCallback<int[]> OnSortOrderChanged { get; set; }

    /// <summary>バーのドラッグ中、移動日数が変わるたびに呼ばれる（<see cref="Editable"/> のときのみ）。</summary>
    [Parameter] public EventCallback<GanttBarDragArgs> OnBarDragging { get; set; }

    /// <summary>バーがドロップされたときに呼ばれる（<see cref="Editable"/> のときのみ）。</summary>
    [Parameter] public EventCallback<GanttBarDragArgs> OnBarDropped { get; set; }

    /// <summary>バーのドラッグが Esc キー等で取り消されたときに呼ばれる（<see cref="Editable"/> のときのみ）。</summary>
    [Parameter] public EventCallback OnBarDragCanceled { get; set; }

    /// <summary>
    /// タイムラインに表示するマイルストーン。<see langword="null"/> または空の場合は、
    /// 時間軸ヘッダーのマイルストーン段を表示しない。
    /// </summary>
    [Parameter] public IReadOnlyList<Milestone>? Milestones { get; set; }

    /// <summary>
    /// 列見出しから開くフィルターの中身（引数は開いた列）。<see langword="null"/> の場合は列見出しをボタンにしない。
    /// </summary>
    [Parameter] public RenderFragment<GanttFilterKind>? FilterMenu { get; set; }

    /// <summary>絞り込み中の列。見出しの見た目を変える。</summary>
    [Parameter] public IReadOnlySet<GanttFilterKind> FilteredColumns { get; set; } = new HashSet<GanttFilterKind>();

    /// <summary>フィルターを開いている列。開いていない場合は <see langword="null"/>。</summary>
    [Parameter] public GanttFilterKind? OpenFilterColumn { get; set; }

    /// <summary>フィルターを開いている列が変わったときに呼ばれる。</summary>
    [Parameter] public EventCallback<GanttFilterKind?> OpenFilterColumnChanged { get; set; }

    /// <summary>時間軸ヘッダー上段のセル一覧。<see cref="Columns"/> と <see cref="Scale"/> から構築する。</summary>
    private List<ChartHeaderGroup> HeaderGroups { get; set; } = [];

    /// <summary>
    /// 描画するマイルストーンの一覧（日付順）。<see cref="Milestones"/> のうちタイムラインの範囲内のものから構築する。
    /// </summary>
    private List<MilestoneMark> MilestoneMarks { get; set; } = [];

    /// <summary>「日ごとの負荷」の積み上げ部分の高さ（px）。</summary>
    private const int LoadChartHeight = 76;

    /// <summary>「日ごとの負荷」の1人日分の高さの最大値（px）。</summary>
    private const int LoadUnitMaxHeight = 16;

    /// <summary>末端タスク同士の依存線（SVG パス）。</summary>
    private List<string> _dependencyPaths = [];

    /// <summary>今日の縦線の位置のインラインスタイル。今日がタイムラインの範囲外の場合は <see langword="null"/>。</summary>
    private string? _todayLineStyle;

    /// <summary>「日ごとの負荷」を表示するか。</summary>
    private bool ShowsDailyLoads => DailyLoads is not null && Scale == ChartScale.Day;

    /// <summary>「日ごとの負荷」の1人日分の高さ（px）。最も高い日と上限線が収まるように決める。</summary>
    private int LoadUnitHeight { get; set; } = LoadUnitMaxHeight;

    /// <summary>タスク一覧をタスク名だけの表示にしているか。</summary>
    private bool _isNameOnly;

    private ElementReference _rootElement;
    private ElementReference _scrollElement;
    private ElementReference _rowsElement;
    private ElementReference _splitterElement;
    private ElementReference _hscrollElement;
    private IJSObjectReference? _module;
    private DotNetObjectReference<GanttView>? _dotNetRef;

    #region Lifecycle

    /// <summary>パラメーターの変更に合わせて、時間軸ヘッダー上段のセル一覧と、マイルストーン・今日の線・依存線・負荷の表示を作り直す。</summary>
    protected override void OnParametersSet()
    {
        HeaderGroups = GanttChartLayoutHelper.BuildHeaderGroups(Scale, Columns);
        MilestoneMarks = BuildMilestoneMarks();
        _dependencyPaths = GanttChartLayoutHelper.BuildDependencyPaths(Scale, ChartStart, Rows);
        _todayLineStyle = BuildTodayLineStyle();

        var maxLoad = Math.Max(AssigneeCount, DailyLoads is { Count: > 0 } loads ? loads.Max(l => l.Segments.Count) : 0);
        LoadUnitHeight = maxLoad == 0 ? LoadUnitMaxHeight : Math.Clamp(LoadChartHeight / maxLoad, 2, LoadUnitMaxHeight);
    }

    /// <summary>
    /// 初回描画後に JS モジュールを読み込み、スプリッター・横スクロールバー・並び替えを初期化して今日の列へスクロールする。
    /// 2回目以降の描画後は、担当者列の幅と横スクロールバーを描画内容に合わせて更新する。
    /// </summary>
    /// <param name="firstRender">初回描画かどうか。</param>
    /// <returns>非同期処理のタスク。</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _module = await JS.InvokeAsync<IJSObjectReference>("import", "./Components/Gantt/GanttView.razor.js");
            _dotNetRef = DotNetObjectReference.Create(this);
            await _module.InvokeVoidAsync("init", _rootElement, _scrollElement, _rowsElement, _splitterElement,
                _hscrollElement, _dotNetRef, Editable, TaskListMaxWidth);
            await CenterTodayAsync();
            return;
        }

        if (_module is not null)
            await _module.InvokeVoidAsync("refresh", _rootElement);
    }

    /// <summary>JS 側の並び替え・イベントを破棄し、JS モジュールと .NET オブジェクト参照を解放する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    public async ValueTask DisposeAsync()
    {
        // 破棄後に CenterTodayAsync が呼ばれても、破棄済みのモジュールを使わないようにする
        var module = _module;
        _module = null;
        if (module is not null)
        {
            try
            {
                await module.InvokeVoidAsync("dispose", _rootElement);
                await module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // WebView が既に破棄されている場合は後始末不要
            }
        }
        _dotNetRef?.Dispose();
    }

    #endregion

    #region スクロール

    /// <summary>
    /// 今日の列が、表示領域からタスク一覧の幅を除いたタイムラインの見えている部分の中央に来るよう横スクロールする。
    /// 列がない場合、JS モジュールの読み込み前・破棄後の場合は何もしない。
    /// </summary>
    /// <returns>非同期処理のタスク。</returns>
    public async Task CenterTodayAsync()
    {
        if (_module is null || Columns.Count == 0) return;
        var todayOffset = GanttChartLayoutHelper.GetPixelOffset(Scale, ChartStart, Today)
                          + GanttChartLayoutHelper.GetColumnWidth(Scale) / 2;
        await _module.InvokeVoidAsync("centerTimeline", _scrollElement, todayOffset);
    }

    #endregion

    #region タスク名だけの表示

    /// <summary>
    /// タスク一覧を、タスク名だけの表示と通常の表示とで切り替える。列の表示と幅の変更は JS 側で行う。
    /// JS モジュールの読み込み前の場合は何もしない。
    /// </summary>
    /// <returns>非同期処理のタスク。</returns>
    private async Task ToggleNameOnlyAsync()
    {
        if (_module is null) return;
        _isNameOnly = !_isNameOnly;
        await _module.InvokeVoidAsync("setNameOnly", _rootElement, _isNameOnly);
    }

    #endregion

    #region 列のフィルター

    /// <summary>列見出しが押されたときに、その列のフィルターを開く。開いている列の場合は閉じる。</summary>
    /// <param name="column">対象の列。</param>
    /// <returns>非同期処理のタスク。</returns>
    private Task ToggleFilterMenuAsync(GanttFilterKind column)
        => OpenFilterColumnChanged.InvokeAsync(OpenFilterColumn == column ? null : column);

    /// <summary>フィルターの外側が押されたとき・Esc キーが押されたときに JS から呼ばれ、フィルターを閉じる。</summary>
    /// <returns>非同期処理のタスク。</returns>
    [JSInvokable]
    public Task NotifyFilterMenuClosed() => OpenFilterColumnChanged.InvokeAsync(null);

    #endregion

    #region D&D 並び替え

    /// <summary>SortableJS からドロップ完了時に呼ばれ、<see cref="OnSortOrderChanged"/> をページへ通知する。</summary>
    /// <param name="taskIds">画面上に表示されている兄弟タスクIDの新しい順序。</param>
    /// <returns>非同期処理のタスク。</returns>
    [JSInvokable]
    public Task NotifySortOrderChanged(int[] taskIds) => OnSortOrderChanged.InvokeAsync(taskIds);

    #endregion

    #region バーのドラッグ

    /// <summary>バーのドラッグ中に JS から呼ばれ、<see cref="OnBarDragging"/> をページへ通知する。</summary>
    /// <param name="taskId">対象のタスクID。</param>
    /// <param name="deltaDays">ドラッグ開始位置からの移動日数。</param>
    /// <param name="resizesEnd">バーの右端のドラッグ（終了日だけの変更）か。</param>
    /// <returns>非同期処理のタスク。</returns>
    [JSInvokable]
    public Task NotifyBarDragging(int taskId, int deltaDays, bool resizesEnd)
        => OnBarDragging.InvokeAsync(new GanttBarDragArgs(taskId, deltaDays, resizesEnd));

    /// <summary>バーのドロップ時に JS から呼ばれ、<see cref="OnBarDropped"/> をページへ通知する。</summary>
    /// <param name="taskId">対象のタスクID。</param>
    /// <param name="deltaDays">ドラッグ開始位置からの移動日数。</param>
    /// <param name="resizesEnd">バーの右端のドラッグ（終了日だけの変更）か。</param>
    /// <returns>非同期処理のタスク。</returns>
    [JSInvokable]
    public Task NotifyBarDropped(int taskId, int deltaDays, bool resizesEnd)
        => OnBarDropped.InvokeAsync(new GanttBarDragArgs(taskId, deltaDays, resizesEnd));

    /// <summary>バーのドラッグの取り消し時に JS から呼ばれ、<see cref="OnBarDragCanceled"/> をページへ通知する。</summary>
    /// <returns>非同期処理のタスク。</returns>
    [JSInvokable]
    public Task NotifyBarDragCanceled() => OnBarDragCanceled.InvokeAsync();

    #endregion

    #region マイルストーン・今日の線

    /// <summary>今日の縦線の位置を求める。</summary>
    /// <returns>今日の1日分の幅の中央を表すインラインスタイル。タイムラインの範囲外の場合は <see langword="null"/>。</returns>
    private string? BuildTodayLineStyle()
    {
        var left = GanttChartLayoutHelper.GetDateCenterOffset(Scale, ChartStart, Today);
        return left < 0 || left > Columns.Count * GanttChartLayoutHelper.GetColumnWidth(Scale)
            ? null
            : FormattableString.Invariant($"left:{left:F1}px");
    }

    /// <summary>
    /// <see cref="Milestones"/> から描画するマイルストーンの一覧を構築する。
    /// 位置はマイルストーンの日付の中央とし、タイムラインの範囲外（左端より前・右端より後）のものは含めない。
    /// </summary>
    /// <returns>描画するマイルストーンの一覧（日付順）。マイルストーンがない場合は空。</returns>
    private List<MilestoneMark> BuildMilestoneMarks()
    {
        if (Milestones is not { Count: > 0 } || Columns.Count == 0) return [];

        var timelineWidth = Columns.Count * GanttChartLayoutHelper.GetColumnWidth(Scale);
        var marks = new List<MilestoneMark>();
        foreach (var milestone in Milestones.OrderBy(m => m.Date))
        {
            var left = GanttChartLayoutHelper.GetDateCenterOffset(Scale, ChartStart, milestone.Date);
            if (left < 0 || left > timelineWidth) continue;
            marks.Add(new MilestoneMark(
                milestone,
                FormattableString.Invariant($"left:{left:F1}px"),
                $"{milestone.Date:yyyy/MM/dd} {milestone.Name}"));
        }
        return marks;
    }

    #endregion

    #region 表示ヘルパー

    /// <summary>
    /// タイムラインの1列分の幅と1日分の幅、行の高さを CSS 変数として設定するインラインスタイルを返す。
    /// </summary>
    /// <returns>"--gantt-col-width:32px;…" 形式のインラインスタイル。</returns>
    private string GetGridStyle()
        => FormattableString.Invariant($"--gantt-col-width:{GanttChartLayoutHelper.GetColumnWidth(Scale)}px;")
           + FormattableString.Invariant($"--gantt-day-width:{GanttChartLayoutHelper.GetPixelsPerDay(Scale):F3};")
           + $"--gantt-row-height:{GanttChartLayoutHelper.TaskRowHeight}px;"
           + $"--gantt-group-row-height:{GanttChartLayoutHelper.ProjectHeaderRowHeight}px";

    /// <summary>ヘッダーのタイムライン列に適用する CSS クラス名を返す。</summary>
    /// <param name="col">対象チャート列。</param>
    /// <returns>CSS クラス名。該当なしの場合は空文字。</returns>
    private string GetColumnClass(ChartColumn col)
        => GanttChartLayoutHelper.GetColumnCssClass(Scale, col, Today)
           + (GanttChartLayoutHelper.IsHeaderGroupStart(Scale, col) ? " col-group-start" : "");

    /// <summary>タスク行に表示する担当者名を返す。</summary>
    /// <param name="node">対象タスクノード。</param>
    /// <returns>担当者名。親タスク・未割り当て・不明の場合は "-"。</returns>
    private string GetAssigneeName(TaskNode node)
        => !node.HasChildren && node.Task.AssigneeId is { } id && AssigneeNames.TryGetValue(id, out var name) ? name : "-";

    /// <summary>タスクに付与されたタグ名を返す。</summary>
    /// <param name="node">対象タスクノード。</param>
    /// <returns>タグ名の一覧。タグを表示しない場合・タグがない場合は <see langword="null"/>。</returns>
    private IReadOnlyList<string>? GetTagNames(TaskNode node)
        => TaskTags is not null && TaskTags.TryGetValue(node.Task.Id, out var names) ? names : null;

    /// <summary>名前の分かる担当者が割り当てられた末端タスクかどうかを返す。</summary>
    /// <param name="node">対象タスクノード。</param>
    /// <returns>担当者のアイコンを表示する場合は <see langword="true"/>。</returns>
    private bool HasAssignee(TaskNode node)
        => !node.HasChildren && node.Task.AssigneeId is { } id
           && AssigneeNames.TryGetValue(id, out var name) && name.Length > 0;

    /// <summary>末端タスクのバーの色を返す。</summary>
    /// <param name="node">対象タスクノード。</param>
    /// <returns>担当者の表示色。未割り当て・不明の場合は「担当者なし」の色。</returns>
    private string GetBarColor(TaskNode node)
        => node.Task.AssigneeId is { } id && AssigneeColors.TryGetValue(id, out var color)
            ? color
            : AssigneeColorHelper.UnassignedColor;

    /// <summary>進捗列に表示する進捗率を返す。</summary>
    /// <param name="node">対象タスクノード。</param>
    /// <returns>末端タスクは入力された進捗率、親タスクは配下の末端タスクを予定工数で重み付けした平均。</returns>
    private static int? GetProgressPercent(TaskNode node)
        => node.HasChildren
            ? TaskSummaryHelper.CalcProgress(TaskSummaryHelper.GetLeafTasks(node.Children)) is { } average
                ? (int)Math.Round(average)
                : null
            : node.Task.Progress;

    /// <summary>担当者の稼働日の重複日数を返す。</summary>
    /// <param name="node">対象タスクノード。</param>
    /// <returns>重複日数。警告を表示しない設定・親タスク・重複なしの場合は 0。</returns>
    private int GetOverlapDays(TaskNode node)
        => ShowWarnings && !node.HasChildren && OverlapDays is not null ? OverlapDays.GetValueOrDefault(node.Task.Id) : 0;

    /// <summary>期限の超過日数を返す。</summary>
    /// <param name="node">対象タスクノード。</param>
    /// <returns>超過日数。警告を表示しない設定・親タスク・期限内の場合は 0。</returns>
    private int GetOverdueDays(TaskNode node)
        => ShowWarnings && !node.HasChildren ? WorkloadHelper.GetOverdueDays(node.Task, Today) : 0;

    /// <summary>先行タスクの終了日以前に開始する場合の、先行タスクの情報を返す。</summary>
    /// <param name="node">対象タスクノード。</param>
    /// <returns>先行タスクの情報。警告を表示しない設定・該当しない場合は <see langword="null"/>。</returns>
    private PredecessorConflict? GetPredecessorConflict(TaskNode node)
        => ShowWarnings ? PredecessorConflicts?.GetValueOrDefault(node.Task.Id) : null;

    /// <summary>行の担当者の個人休日を返す。</summary>
    /// <param name="node">対象タスクノード。</param>
    /// <returns>個人休日の集合。親タスク・未割り当て・色分けしない場合は <see langword="null"/>。</returns>
    private IReadOnlySet<DateOnly>? GetPersonalHolidays(TaskNode node)
        => !node.HasChildren && node.Task.AssigneeId is { } id && AssigneeHolidays is not null
           && AssigneeHolidays.TryGetValue(id, out var holidays) ? holidays : null;

    #endregion
}
