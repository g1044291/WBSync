// GanttView コンポーネントの JS（JS isolation）。
// 要素は ElementReference で受け取る。SortableJS は index.html で読み込み済みのグローバル Sortable を使う。

/** タスク名列の最小幅（px）。CSS の .col-name の min-width と一致させる。 */
const NAME_COL_MIN_WIDTH = 120;
/** 担当者列の最小幅（px）。 */
const ASSIGNEE_COL_MIN_WIDTH = 72;

/** タスクバー内のラベルの左右の余白とタスク名・進捗率の間隔（px）。CSS の .task-bar-label / .task-bar-percent と一致させる。 */
const BAR_LABEL_PADDING = 8;

/** ルート要素ごとの後始末処理。 */
const cleanups = new WeakMap();

/**
 * スプリッター・横スクロールバー・D&D 並び替えを初期化する。
 * @param {HTMLElement} root GanttView のルート要素（CSS 変数 --task-list-width を持つ）
 * @param {HTMLElement} scroll スクロール領域（ドラッグ中に is-dragging クラスを付ける）
 * @param {HTMLElement} rows 行の一覧のコンテナ（SortableJS の対象）
 * @param {HTMLElement} splitter スプリッター要素
 * @param {HTMLElement} hscroll タイムライン部分の下に置く横スクロールバー
 * @param {any} dotNetRef GanttView の DotNetObjectReference
 * @param {boolean} editable 並び替えを有効にするか
 * @param {number} maxWidth タスク一覧の最大幅（px）
 */
export function init(root, scroll, rows, splitter, hscroll, dotNetRef, editable, maxWidth) {
    const disposers = [];
    disposers.push(initSplitter(root, splitter, maxWidth));
    disposers.push(initHorizontalScrollbar(root, scroll, hscroll));
    if (editable) disposers.push(initSortable(scroll, rows, dotNetRef));
    cleanups.set(root, () => disposers.forEach(d => d()));
    refresh(root);
}

/**
 * 描画内容に合わせて列幅と横スクロールバーを更新する。描画のたびに呼ぶ。
 * @param {HTMLElement} root GanttView のルート要素
 */
export function refresh(root) {
    if (!root) return;
    fitAssigneeColumn(root);
    fitBarLabels(root);
    root.dispatchEvent(new Event('gantt-refresh'));
}

/**
 * 担当者列の幅を、表示中の担当者名のうち最も長いものが収まる幅にする（最小 72px）。
 * 担当者列が広がってタスク名列が最小幅を下回る場合は、タスク一覧の幅を広げる。
 */
function fitAssigneeColumn(root) {
    let maxText = 0;
    root.querySelectorAll('.assignee-text').forEach(el => { maxText = Math.max(maxText, el.offsetWidth); });
    // 左右の padding 8px ×2 と右の境界線 1px
    const width = Math.max(ASSIGNEE_COL_MIN_WIDTH, Math.ceil(maxText) + 17);
    root.style.setProperty('--assignee-col-width', width + 'px');

    const min = getMinTaskListWidth(root);
    if (getTaskListWidth(root) < min) root.style.setProperty('--task-list-width', min + 'px');
}

/**
 * タスクバーの中にタスク名と進捗率が収まるかを判定し、収まらないバーには is-label-outside クラスを付ける
 * （CSS でタスク名をバーの右外に出し、進捗率を隠す）。
 */
function fitBarLabels(root) {
    const bars = root.querySelectorAll('.task-bar-leaf');
    // 読み取り（レイアウト計算）をまとめてから書き込み、強制リフローを繰り返さない
    const results = Array.from(bars, bar => {
        const label = bar.querySelector('.task-bar-label');
        const percent = bar.querySelector('.task-bar-percent');
        if (!label || !percent) return false;
        const needed = label.scrollWidth + percent.scrollWidth + BAR_LABEL_PADDING * 3;
        return needed > bar.clientWidth;
    });
    bars.forEach((bar, i) => bar.classList.toggle('is-label-outside', results[i]));
}

/** タスク一覧の現在の幅（px）。 */
function getTaskListWidth(root) {
    return parseFloat(getComputedStyle(root).getPropertyValue('--task-list-width')) || 0;
}

/** タスク一覧の最小幅（px）。タスク名列以外の列幅の合計＋タスク名列の最小幅＋境界線。 */
function getMinTaskListWidth(root) {
    const corner = root.querySelector('.gantt-corner');
    if (!corner) return 0;
    let fixed = 0;
    corner.querySelectorAll('.col:not(.col-name)').forEach(el => { fixed += el.offsetWidth; });
    const border = parseFloat(getComputedStyle(corner).borderRightWidth) || 0;
    return Math.ceil(fixed + NAME_COL_MIN_WIDTH + border);
}

/**
 * スプリッターのドラッグでタスク一覧の幅（--task-list-width）を変える。
 * @returns {() => void} 後始末処理
 */
function initSplitter(root, splitter, maxWidth) {
    let startX = 0;
    let startWidth = 0;

    const onDown = (e) => {
        e.preventDefault();
        startX = e.clientX;
        startWidth = getTaskListWidth(root);
        splitter.setPointerCapture(e.pointerId);
        splitter.classList.add('is-resizing');
        document.body.style.cursor = 'col-resize';
        document.body.style.userSelect = 'none';
    };

    const onMove = (e) => {
        if (!splitter.hasPointerCapture(e.pointerId)) return;
        const min = getMinTaskListWidth(root);
        // 表示領域の幅を超えないよう、タイムラインを最低 100px 残す
        const upper = Math.max(min, Math.min(maxWidth, root.clientWidth - 100));
        const newWidth = Math.min(upper, Math.max(min, startWidth + (e.clientX - startX)));
        root.style.setProperty('--task-list-width', newWidth + 'px');
    };

    const onUp = (e) => {
        if (!splitter.hasPointerCapture(e.pointerId)) return;
        splitter.releasePointerCapture(e.pointerId);
        splitter.classList.remove('is-resizing');
        document.body.style.cursor = '';
        document.body.style.userSelect = '';
    };

    splitter.addEventListener('pointerdown', onDown);
    splitter.addEventListener('pointermove', onMove);
    splitter.addEventListener('pointerup', onUp);
    return () => {
        splitter.removeEventListener('pointerdown', onDown);
        splitter.removeEventListener('pointermove', onMove);
        splitter.removeEventListener('pointerup', onUp);
    };
}

/**
 * スクロール領域の横スクロールバーは CSS で隠し、代わりにタイムライン部分の下にだけ横スクロールバーを置く。
 * 置いたスクロールバーとスクロール領域の横位置を相互に反映する。
 * @returns {() => void} 後始末処理
 */
function initHorizontalScrollbar(root, scroll, hscroll) {
    const inner = hscroll.firstElementChild;

    const update = () => {
        const taskListWidth = getTaskListWidth(root);
        const verticalScrollbarWidth = scroll.offsetWidth - scroll.clientWidth;
        root.style.setProperty('--vscroll-width', verticalScrollbarWidth + 'px');
        inner.style.width = Math.max(0, scroll.scrollWidth - taskListWidth) + 'px';
        hscroll.scrollLeft = scroll.scrollLeft;
    };

    const onScroll = () => {
        if (hscroll.scrollLeft !== scroll.scrollLeft) hscroll.scrollLeft = scroll.scrollLeft;
    };
    const onBarScroll = () => {
        if (scroll.scrollLeft !== hscroll.scrollLeft) scroll.scrollLeft = hscroll.scrollLeft;
    };

    scroll.addEventListener('scroll', onScroll, { passive: true });
    hscroll.addEventListener('scroll', onBarScroll, { passive: true });
    root.addEventListener('gantt-refresh', update);

    // タスク一覧の幅・スケール・ウィンドウサイズの変更に追従する
    const observer = new ResizeObserver(update);
    observer.observe(scroll);
    if (scroll.firstElementChild) observer.observe(scroll.firstElementChild);

    return () => {
        scroll.removeEventListener('scroll', onScroll);
        hscroll.removeEventListener('scroll', onBarScroll);
        root.removeEventListener('gantt-refresh', update);
        observer.disconnect();
    };
}

/**
 * 行全体を対象に、同一階層内のみの D&D 並び替えを有効にする。
 * @returns {() => void} 後始末処理
 */
function initSortable(scroll, rows, dotNetRef) {
    const sortable = new Sortable(rows, {
        animation: 150,
        draggable: '[data-task-id]',
        // WebView2 では HTML5 DnD が不安定なため SortableJS 独自実装を使用
        forceFallback: true,
        fallbackClass: 'task-row-dragging',
        onStart: () => { scroll.classList.add('is-dragging'); },
        // 同一階層のみ許可：dragged と related の data-parent-id が一致しなければ移動不可
        onMove: (evt) => {
            if (!evt.related) return true;
            const draggedParent = evt.dragged.dataset.parentId ?? '';
            const relatedParent = evt.related.dataset.parentId ?? '';
            return draggedParent === relatedParent;
        },
        onEnd: (evt) => {
            scroll.classList.remove('is-dragging');
            // ドロップ後、同一 parent-id のすべての兄弟を順番に列挙して Blazor へ通知
            const draggedParentId = evt.item.dataset.parentId ?? '';
            const siblings = Array.from(rows.querySelectorAll(`[data-task-id][data-parent-id="${draggedParentId}"]`));
            const taskIds = siblings.map(el => parseInt(el.dataset.taskId, 10));
            dotNetRef.invokeMethodAsync('NotifySortOrderChanged', taskIds);
        }
    });
    return () => sortable.destroy();
}

/**
 * 指定位置（タイムライン左端からの px）が、表示領域からタスク一覧の幅を除いた
 * タイムラインの見えている部分の中央に来るよう横スクロールする。
 * @param {HTMLElement} scroll スクロール領域
 * @param {number} timelineOffsetPx タイムライン左端からの位置（px）
 */
export function centerTimeline(scroll, timelineOffsetPx) {
    if (!scroll) return;
    const corner = scroll.querySelector('.gantt-corner');
    const taskListWidth = corner ? corner.offsetWidth : 0;
    // コンテンツ上の目標位置 = taskListWidth + offset、見えているタイムラインの中央 = scrollLeft + (taskListWidth + clientWidth) / 2
    scroll.scrollLeft = Math.max(0, timelineOffsetPx + taskListWidth / 2 - scroll.clientWidth / 2);
}

/**
 * 並び替え・スプリッター・横スクロールバーのイベントを破棄する。
 * @param {HTMLElement} root GanttView のルート要素
 */
export function dispose(root) {
    cleanups.get(root)?.();
    cleanups.delete(root);
}
