// GanttView コンポーネントの JS（JS isolation）。
// 要素は ElementReference で受け取る。SortableJS は index.html で読み込み済みのグローバル Sortable を使う。

/** タスク名列の最小幅（px）。CSS の .col-name の min-width と一致させる。 */
const NAME_COL_MIN_WIDTH = 120;
/** 担当者列の最小幅（px）。 */
const ASSIGNEE_COL_MIN_WIDTH = 72;

/**
 * タスク一覧が狭いときに非表示にする列（非表示にする順）。1段階ごとに、その段階の列をまとめて非表示にする
 * （開始日と終了日は同時）。広げ直したときは逆順に再表示する。
 * 非表示にした段階数を GanttView のルート要素の data-hide-step に設定し、CSS で列を隠す。
 */
const HIDE_STEPS = [
    ['col-workdays'],
    ['col-status'],
    ['col-start', 'col-end'],
    ['col-assignee'],
    ['col-progress'],
];

/** タスクバー内のラベルの左右の余白とタスク名・進捗率の間隔（px）。CSS の .task-bar-label / .task-bar-percent と一致させる。 */
const BAR_LABEL_PADDING = 9;

/** 担当者のアイコンがある場合に、タスク名の左に加わる幅（px）。CSS の .task-bar-avatar + .task-bar-label と一致させる。 */
const BAR_AVATAR_SPACE = 19;

/** 担当者のアイコンだけを表示できるバーの最小幅（px）。 */
const BAR_AVATAR_MIN_WIDTH = 28;

/** 最後の scroll イベントから、スクロールが止まったとみなすまでの時間（ms）。 */
const SCROLL_END_DELAY = 150;

/** タスク一覧のクリックから、ダブルクリックではないとみなしてスクロールするまでの時間（ms）。 */
const ROW_CLICK_DELAY = 250;

/** タスク一覧のクリックでスクロールしたときに、バーの左に空ける余白（px）。 */
const BAR_SCROLL_MARGIN = 24;

/** タスク名だけの表示にしている間の、ルート要素ごとの切り替え前のタスク一覧の幅（px）。通常の表示の間は持たない。 */
const widthsBeforeNameOnly = new WeakMap();

/** ルート要素ごとの後始末処理。 */
const cleanups = new WeakMap();

/**
 * スプリッター・横スクロールバー・タスク一覧のクリック・D&D 並び替え・バーのドラッグを初期化する。
 * @param {HTMLElement} root GanttView のルート要素（CSS 変数 --task-list-width を持つ）
 * @param {HTMLElement} scroll スクロール領域（ドラッグ中に is-dragging クラスを付ける）
 * @param {HTMLElement} rows 行の一覧のコンテナ（SortableJS の対象）
 * @param {HTMLElement} splitter スプリッター要素
 * @param {HTMLElement} hscroll タイムライン部分の下に置く横スクロールバー
 * @param {any} dotNetRef GanttView の DotNetObjectReference
 * @param {boolean} editable 並び替えとバーのドラッグを有効にするか
 * @param {number} maxWidth タスク一覧の最大幅（px）
 */
export function init(root, scroll, rows, splitter, hscroll, dotNetRef, editable, maxWidth) {
    const disposers = [];
    disposers.push(initSplitter(root, splitter, maxWidth));
    disposers.push(initHorizontalScrollbar(root, scroll, hscroll));
    disposers.push(initScrollingState(scroll));
    disposers.push(initFilterMenu(root, dotNetRef));
    disposers.push(initRowClick(scroll, rows));
    if (editable) {
        disposers.push(initSortable(scroll, rows, dotNetRef));
        disposers.push(initBarDrag(scroll, rows, dotNetRef));
    }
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
    placeFilterMenu(root);
    root.dispatchEvent(new Event('gantt-refresh'));
}

/**
 * タスク一覧を、タスク名だけの表示と通常の表示とで切り替える。
 * タスク名だけにするときは、タスク名列の幅を変えず、隠した列の分だけタスク一覧を狭める。
 * 通常の表示に戻すときは、切り替え前の幅に戻す（その間にスプリッターで変えた幅は引き継がない）。
 * @param {HTMLElement} root GanttView のルート要素
 * @param {boolean} nameOnly タスク名だけの表示にするか
 */
export function setNameOnly(root, nameOnly) {
    if (!root || nameOnly === widthsBeforeNameOnly.has(root)) return;
    let width;
    if (nameOnly) {
        const nameWidth = root.querySelector('.gantt-corner .col-name').getBoundingClientRect().width;
        widthsBeforeNameOnly.set(root, getTaskListWidth(root));
        width = nameWidth + getTaskListBorderWidth(root);
    } else {
        width = widthsBeforeNameOnly.get(root);
        widthsBeforeNameOnly.delete(root);
    }
    root.style.setProperty('--task-list-width', width + 'px');
    fitColumns(root);
}

/**
 * 担当者列の幅を、表示中の担当者名のうち最も長いものが収まる幅にし（最小 72px）、
 * タスク一覧の幅に収まらない列を非表示にする。
 */
function fitAssigneeColumn(root) {
    if (!isColumnHidden(root, 'col-assignee')) measureAssigneeColumn(root);
    fitColumns(root);
}

/**
 * タスク一覧の幅に収まらない列を非表示にする。
 * 担当者列は非表示の間は幅を測れないため、再表示したときに測り直し、その幅で収まる列数を求め直す。
 */
function fitColumns(root) {
    if (updateHiddenColumns(root) && !isColumnHidden(root, 'col-assignee')) {
        measureAssigneeColumn(root);
        updateHiddenColumns(root);
    }
}

/**
 * 担当者列の幅（--assignee-col-width）を、最も長い担当者名が収まる幅にする（最小 72px）。
 * 担当者列が非表示のときは名前の幅を測れないため呼ばない。
 */
function measureAssigneeColumn(root) {
    let maxText = 0;
    root.querySelectorAll('.assignee-text').forEach(el => { maxText = Math.max(maxText, el.offsetWidth); });
    // 左右の padding 8px ×2 と右の境界線 1px
    const width = Math.max(ASSIGNEE_COL_MIN_WIDTH, Math.ceil(maxText) + 17);
    root.style.setProperty('--assignee-col-width', width + 'px');
}

/** 指定の列が非表示になっているか。 */
function isColumnHidden(root, columnClass) {
    return HIDE_STEPS.findIndex(step => step.includes(columnClass)) < getHideStep(root);
}

/** 非表示にしている段階数（HIDE_STEPS の先頭から何段階分の列を隠しているか）。 */
function getHideStep(root) {
    return parseInt(root.dataset.hideStep ?? '0', 10) || 0;
}

/**
 * タスク一覧の幅に、表示中の全列＋タスク名列の最小幅が収まるよう、HIDE_STEPS の順に列を非表示にする
 * （幅が足りていれば逆順に再表示する）。タスク名だけの表示にしている間は、幅によらずすべて非表示にする。
 * ヘッダー行と各タスク行の列は CSS で同時に隠す。
 * @returns {boolean} 非表示にする段階数が変わったか
 */
function updateHiddenColumns(root) {
    const corner = root.querySelector('.gantt-corner');
    if (!corner) return false;
    const available = getTaskListWidth(root) - getTaskListBorderWidth(root) - NAME_COL_MIN_WIDTH;

    // 非表示の列も幅を知る必要があるため、offsetWidth ではなく計算済みスタイルの幅（border-box）を使う
    const columnWidth = (cls) => {
        const el = corner.querySelector('.' + cls);
        return el ? parseFloat(getComputedStyle(el).width) || 0 : 0;
    };
    const widths = HIDE_STEPS.map(step => step.reduce((sum, cls) => sum + columnWidth(cls), 0));
    let total = widths.reduce((sum, w) => sum + w, 0);
    let step = 0;
    // 小数の丸め誤差で境界の列が点滅しないよう 0.5px の余裕を持たせる
    while (step < widths.length && total > available + 0.5) {
        total -= widths[step];
        step++;
    }
    if (widthsBeforeNameOnly.has(root)) step = HIDE_STEPS.length;

    if (step === getHideStep(root)) return false;
    root.dataset.hideStep = String(step);
    return true;
}

/**
 * タスクバーの中に担当者のアイコン・タスク名・進捗率が収まるかを判定し、収まらないバーにクラスを付ける。
 *   is-compact：進捗率を隠す / is-label-outside：タスク名をバーの右外に出し、進捗率を隠す / is-tiny：アイコンも隠す
 */
function fitBarLabels(root) {
    const bars = root.querySelectorAll('.task-bar-leaf');
    // 読み取り（レイアウト計算）をまとめてから書き込み、強制リフローを繰り返さない
    const results = Array.from(bars, bar => {
        const label = bar.querySelector('.task-bar-label');
        const percent = bar.querySelector('.task-bar-percent');
        if (!label || !percent) return null;
        const width = bar.clientWidth;
        const labelOnly = (bar.querySelector('.task-bar-avatar') ? BAR_AVATAR_SPACE : 0)
            + label.scrollWidth + BAR_LABEL_PADDING * 2;
        return {
            compact: labelOnly + percent.scrollWidth + BAR_LABEL_PADDING > width,
            outside: labelOnly > width,
            tiny: width < BAR_AVATAR_MIN_WIDTH,
        };
    });
    bars.forEach((bar, i) => {
        bar.classList.toggle('is-compact', results[i]?.compact ?? false);
        bar.classList.toggle('is-label-outside', results[i]?.outside ?? false);
        bar.classList.toggle('is-tiny', results[i]?.tiny ?? false);
    });
    placeDragTip(root);
}

/**
 * ドラッグ中の吹き出しを表示領域に収める。下端（日ごとの負荷の上端）に隠れる場合はバーの上に出し、
 * 右端からはみ出す場合はその分だけ左へずらす。
 */
function placeDragTip(root) {
    const tip = root.querySelector('.task-bar-tip');
    if (!tip) return;
    const bar = tip.parentElement;
    const limit = (root.querySelector('.gantt-load-row') ?? root.querySelector('.gantt-hscroll')).getBoundingClientRect().top;
    const barLeft = bar.getBoundingClientRect().left;
    const scroll = root.querySelector('.gantt-scroll');
    const right = scroll.getBoundingClientRect().left + scroll.clientWidth - 8;
    tip.style.left = Math.min(0, right - barLeft - tip.offsetWidth) + 'px';
    bar.classList.toggle('is-tip-above', bar.getBoundingClientRect().bottom + 6 + tip.offsetHeight > limit);
}

/** 列のフィルターを、開いた列の見出しの下に置く。右端・下端からはみ出さないようにし、開いた直後はフォーカスを移す。 */
function placeFilterMenu(root) {
    const menu = root.querySelector('.gantt-filter-menu');
    const button = root.querySelector('.gantt-filter-btn[aria-expanded="true"]');
    if (!menu || !button) return;
    const rootRect = root.getBoundingClientRect();
    const buttonRect = button.getBoundingClientRect();
    const top = buttonRect.bottom - rootRect.top + 4;
    const left = Math.min(buttonRect.left - rootRect.left, root.clientWidth - menu.offsetWidth - 8);
    menu.style.top = top + 'px';
    menu.style.left = Math.max(4, left) + 'px';
    menu.style.maxHeight = (root.clientHeight - top - 8) + 'px';
    if (menu.hasAttribute('data-placed')) return;
    menu.setAttribute('data-placed', '');
    menu.focus({ preventScroll: true });
}

/**
 * 列のフィルターの外側を押したとき・Esc キーを押したときに閉じる。
 * 閉じる前にフォーカスを外し、入力中の日付・進捗率を確定させる（change イベントを先に届ける）。
 * @returns {() => void} 後始末処理
 */
function initFilterMenu(root, dotNetRef) {
    const close = (menu) => {
        if (menu.contains(document.activeElement)) document.activeElement.blur();
        dotNetRef.invokeMethodAsync('NotifyFilterMenuClosed');
    };

    const onPointerDown = (e) => {
        const menu = root.querySelector('.gantt-filter-menu');
        // 列見出しのボタンは、クリックの処理で閉じる・別の列に切り替える
        if (menu && !menu.contains(e.target) && !e.target.closest('.gantt-filter-btn')) close(menu);
    };

    const onKeyDown = (e) => {
        const menu = root.querySelector('.gantt-filter-menu');
        if (!menu || e.key !== 'Escape') return;
        const button = root.querySelector('.gantt-filter-btn[aria-expanded="true"]');
        close(menu);
        button?.focus();
    };

    document.addEventListener('pointerdown', onPointerDown, true);
    document.addEventListener('keydown', onKeyDown);
    return () => {
        document.removeEventListener('pointerdown', onPointerDown, true);
        document.removeEventListener('keydown', onKeyDown);
    };
}

/** タスク一覧の現在の幅（px）。 */
function getTaskListWidth(root) {
    return parseFloat(getComputedStyle(root).getPropertyValue('--task-list-width')) || 0;
}

/** タスク一覧の右の境界線の幅（px）。 */
function getTaskListBorderWidth(root) {
    const corner = root.querySelector('.gantt-corner');
    return corner ? parseFloat(getComputedStyle(corner).borderRightWidth) || 0 : 0;
}

/**
 * タスク一覧の最小幅（px）。タスク名列の最小幅＋境界線（タスク名列以外の列はすべて非表示にできるため含めない）。
 */
function getMinTaskListWidth(root) {
    return Math.ceil(NAME_COL_MIN_WIDTH + getTaskListBorderWidth(root));
}

/**
 * スプリッターのドラッグでタスク一覧の幅（--task-list-width）を変え、幅に収まらない列を非表示にする。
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
        fitColumns(root);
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
 *
 * scroll イベントは scrollLeft を書き込んだ直後ではなく次のフレームで届く。そのため、反映先で起きた
 * scroll イベント（自分の書き込みによるもの）をそのまま反映し返すと、滑らかなスクロールの途中で
 * 反映元が1フレーム前の位置へ引き戻され、スクロールがもっさりする。
 * これを防ぐため、書き込んだ値を覚えておき、その値と同じ位置での scroll イベントは反映し返さない。
 * @returns {() => void} 後始末処理
 */
function initHorizontalScrollbar(root, scroll, hscroll) {
    const inner = hscroll.firstElementChild;
    /** 要素ごとの、JS が最後に書き込んだ scrollLeft（書き込みによる scroll イベントの判定用）。 */
    const written = new Map();

    /** target の横位置を value にする。書き込んだ場合は、その結果の位置を記録する。 */
    const setScrollLeft = (target, value) => {
        if (target.scrollLeft === value) return;
        target.scrollLeft = value;
        // 端で丸められることがあるため、実際に設定された位置を記録する
        written.set(target, target.scrollLeft);
    };

    /** source の scroll イベントのとき、自分の書き込みによるものでなければ target へ反映する。 */
    const sync = (source, target) => {
        const position = source.scrollLeft;
        if (written.has(source)) {
            const expected = written.get(source);
            written.delete(source);
            if (position === expected) return;
        }
        setScrollLeft(target, position);
    };

    const update = () => {
        const taskListWidth = getTaskListWidth(root);
        const verticalScrollbarWidth = scroll.offsetWidth - scroll.clientWidth;
        root.style.setProperty('--vscroll-width', verticalScrollbarWidth + 'px');
        inner.style.width = Math.max(0, scroll.scrollWidth - taskListWidth) + 'px';
        setScrollLeft(hscroll, scroll.scrollLeft);
    };

    const onScroll = () => sync(scroll, hscroll);
    const onBarScroll = () => sync(hscroll, scroll);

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
 * スクロール中はスクロール領域に is-scrolling クラスを付け、止まってから SCROLL_END_DELAY ms 後に外す。
 * スクロールでマウスの下の行が変わるたびに行ホバーの再描画が起きないよう、CSS でスクロール中のホバーを止めるために使う。
 * @returns {() => void} 後始末処理
 */
function initScrollingState(scroll) {
    let timer = 0;

    const onScroll = () => {
        if (timer === 0) scroll.classList.add('is-scrolling');
        else clearTimeout(timer);
        timer = setTimeout(() => {
            timer = 0;
            scroll.classList.remove('is-scrolling');
        }, SCROLL_END_DELAY);
    };

    scroll.addEventListener('scroll', onScroll, { passive: true });
    return () => {
        scroll.removeEventListener('scroll', onScroll);
        clearTimeout(timer);
    };
}

/**
 * タスク一覧のセルのクリックで、そのタスクのバーの先頭がタイムラインの見えている部分の左端あたりに来るよう横スクロールする。
 * バーのない行（日付が未設定のタスク）では何もしない。並び替えのドロップ直後のクリックは SortableJS が止めるため届かない。
 *
 * ダブルクリックではスクロールしないよう、1回目のクリックから ROW_CLICK_DELAY ms 待つ。
 * ダブルクリックとみなす間隔は Windows の設定で決まり、これより長いことがある。待ち時間の後に2回目が来た場合は、
 * スクロール前の位置へ戻す（待ち時間を長くすると、クリックの反応が遅くなるため）。
 * @returns {() => void} 後始末処理
 */
function initRowClick(scroll, rows) {
    let timer = 0;
    /** 直前のクリックでスクロールする前の横位置。スクロールしていない場合は null。 */
    let previousScrollLeft = null;

    const onClick = (e) => {
        const cells = e.target.closest('.gantt-task-row .gantt-task-cells');
        // 展開／折りたたみボタンは対象外
        if (!cells || e.target.closest('button')) return;

        clearTimeout(timer);
        if (e.detail > 1) {
            if (previousScrollLeft !== null) scroll.scrollLeft = previousScrollLeft;
            previousScrollLeft = null;
            return;
        }

        previousScrollLeft = null;
        timer = setTimeout(() => {
            const bar = cells.parentElement?.querySelector('.task-bar');
            if (!bar || !cells.isConnected) return;
            previousScrollLeft = scroll.scrollLeft;
            // タスク一覧は左に固定されているため、その右端がタイムラインの見えている部分の左端になる
            const distance = bar.getBoundingClientRect().left - cells.getBoundingClientRect().right;
            scroll.scrollLeft += distance - BAR_SCROLL_MARGIN;
        }, ROW_CLICK_DELAY);
    };

    rows.addEventListener('click', onClick);
    return () => {
        clearTimeout(timer);
        rows.removeEventListener('click', onClick);
    };
}

/**
 * 並び替えのドラッグ中にポインターに付いてくる行（SortableJS が作る行の複製）を、表示中のタスク一覧の位置と幅に合わせる。
 * SortableJS は行全体の位置（横スクロールした分だけ左にずれる）と幅を設定するため。タイムラインは CSS で隠す。
 * @param {HTMLElement} row ドラッグしている行
 */
function fitDragGhost(row) {
    const ghost = Sortable.ghost;
    const cells = row.querySelector('.gantt-task-cells');
    if (!ghost || !cells) return;
    const rect = cells.getBoundingClientRect();
    ghost.style.left = rect.left + 'px';
    ghost.style.width = rect.width + 'px';
}

/**
 * 並び替えでドラッグ中の行が、子を持つ兄弟タスクの行の直後（親と子の間）に入ったとき、その配下の最後の行の後ろへ移す。
 * SortableJS は行を親子関係のない平らな一覧として扱い、重なった行の直後に入れるため。
 * @param {HTMLElement} row ドラッグしている行
 */
function moveBelowSubtree(row) {
    const sibling = row.previousElementSibling;
    if (!sibling || (sibling.dataset.parentId ?? '') !== (row.dataset.parentId ?? '')) return;

    const subtreeIds = new Set([sibling.dataset.taskId]);
    let last = null;
    for (let next = row.nextElementSibling; next && subtreeIds.has(next.dataset.parentId); next = next.nextElementSibling) {
        subtreeIds.add(next.dataset.taskId);
        last = next;
    }
    last?.after(row);
}

/**
 * DOM の順序は変えずに、兄弟タスクを配下の行ごと指定の順序で並べて見せる（CSS の order を使う）。
 * order は行ごとに持つため、Blazor が DOM を同じ順序に並べ替えても見た目は変わらない。
 * @param {HTMLElement} rows 行の一覧のコンテナ
 * @param {string} parentId 並べ替える兄弟タスクの親のID（最上位なら空文字）
 * @param {number[]} taskIds 兄弟タスクIDの新しい順序
 */
function showSiblingOrder(rows, parentId, taskIds) {
    const before = [];
    const after = [];
    /** 兄弟タスクのIDごとの、その行と配下の行。 */
    const blocks = new Map(taskIds.map(id => [String(id), []]));
    const subtreeIds = new Set();
    let block = null;
    for (const row of rows.children) {
        const { taskId, parentId: rowParentId } = row.dataset;
        if (rowParentId === parentId) {
            block = blocks.get(taskId);
        } else if (!subtreeIds.has(rowParentId)) {
            (block ? after : before).push(row);
            continue;
        }
        subtreeIds.add(taskId);
        block.push(row);
    }

    [...before, ...[...blocks.values()].flat(), ...after].forEach((row, i) => { row.style.order = i; });
    rows.style.display = 'flex';
    rows.style.flexDirection = 'column';
}

/**
 * {@link showSiblingOrder} で付けた見た目の順序を取り除き、DOM の順序での表示に戻す。
 * @param {HTMLElement} rows 行の一覧のコンテナ
 */
function clearSiblingOrder(rows) {
    for (const row of rows.children) row.style.order = '';
    rows.style.display = '';
    rows.style.flexDirection = '';
}

/**
 * タスク一覧のセルをつかんで行う、同一階層内のみの D&D 並び替えを有効にする。
 * @returns {() => void} 後始末処理
 */
function initSortable(scroll, rows, dotNetRef) {
    /** ドラッグ開始時に、ドラッグする行の直前にあったノード（Blazor のコメントノードを含む）。先頭なら null。 */
    let previousNode = null;

    // 指定した親を持つ行のタスクIDを、画面上の順に返す
    const getSiblingIds = (parentId) =>
        Array.from(rows.querySelectorAll(`[data-task-id][data-parent-id="${parentId}"]`), el => parseInt(el.dataset.taskId, 10));

    const sortable = new Sortable(rows, {
        animation: 150,
        draggable: '[data-task-id]',
        // WebView2 では HTML5 DnD が不安定なため SortableJS 独自実装を使用
        forceFallback: true,
        fallbackClass: 'task-row-dragging',
        // タイムラインからは並び替えを始めない（バーの上は initBarDrag が扱う）
        handle: '.gantt-task-cells',
        // 端に近づけたときの自動スクロールは縦だけにする。並び替えは上下の操作で、
        // 左端に固定したタスク一覧をつかむと、少し左へ動かすだけで横にもスクロールしてしまうため
        scrollFn: (_offsetX, offsetY, _event, _touchEvent, target) => { target.scrollTop += offsetY; },
        onStart: (evt) => {
            previousNode = evt.item.previousSibling;
            scroll.classList.add('is-dragging');
            fitDragGhost(evt.item);
        },
        // 同一階層のみ許可：dragged と related の data-parent-id が一致しなければ移動不可
        onMove: (evt) => {
            if (!evt.related) return true;
            const draggedParent = evt.dragged.dataset.parentId ?? '';
            const relatedParent = evt.related.dataset.parentId ?? '';
            return draggedParent === relatedParent;
        },
        onChange: (evt) => moveBelowSubtree(evt.item),
        onEnd: (evt) => {
            scroll.classList.remove('is-dragging');
            // ドロップ後、同一 parent-id のすべての兄弟を順番に列挙して Blazor へ通知
            const parentId = evt.item.dataset.parentId ?? '';
            const taskIds = getSiblingIds(parentId);

            // 行を元の位置へ戻し、並べ替えは Blazor の再描画に任せる。
            // SortableJS が動かしたままにすると、Blazor が把握している DOM とずれて、再描画後の並びが崩れるため
            if (previousNode) previousNode.after(evt.item);
            else rows.prepend(evt.item);
            previousNode = null;

            const isChanged = getSiblingIds(parentId).some((id, i) => id !== taskIds[i]);
            if (isChanged) saveOrder(parentId, taskIds);
        }
    });

    // 保存と再描画が終わるまでの間も、ドロップした瞬間から新しい並びで見せる。
    // その間に次の並び替えを始めると、見た目と DOM の順序が違うまま動くため、受け付けない
    const saveOrder = async (parentId, taskIds) => {
        showSiblingOrder(rows, parentId, taskIds);
        sortable.option('disabled', true);
        try {
            await dotNetRef.invokeMethodAsync('NotifySortOrderChanged', taskIds);
        } finally {
            clearSiblingOrder(rows);
            sortable.option('disabled', false);
        }
    };
    return () => sortable.destroy();
}

/**
 * タスクバーの横ドラッグを、移動日数に換算して Blazor へ通知する。バーの位置の更新は Blazor の再描画で行う。
 * バーの右端（.task-bar-resize-handle）から始めた場合は、終了日だけの変更として通知する。
 * 移動日数が変わったときだけ通知し、Esc キーで取り消せる。
 * @returns {() => void} 後始末処理
 */
function initBarDrag(scroll, rows, dotNetRef) {
    /** ドラッグ中の状態。ドラッグしていない間は null。 */
    let drag = null;

    const finish = () => {
        const finished = drag;
        drag = null;
        scroll.classList.remove('is-bar-dragging', 'is-bar-resizing');
        document.removeEventListener('keydown', onKeyDown, true);
        if (finished.bar.hasPointerCapture(finished.pointerId)) finished.bar.releasePointerCapture(finished.pointerId);
        return finished;
    };

    const cancel = () => {
        // 日付が変わるまで動かしていなければ Blazor 側は何も始めていない
        if (finish().notified) dotNetRef.invokeMethodAsync('NotifyBarDragCanceled');
    };

    const onKeyDown = (e) => {
        if (e.key !== 'Escape') return;
        e.preventDefault();
        e.stopPropagation();
        cancel();
    };

    const onDown = (e) => {
        const bar = e.target.closest('[data-drag-task-id]');
        if (!bar || e.button !== 0 || drag) return;
        const dayWidth = parseFloat(getComputedStyle(rows).getPropertyValue('--gantt-day-width'));
        if (!(dayWidth > 0)) return;
        const resizesEnd = e.target.closest('.task-bar-resize-handle') !== null;
        drag = {
            bar, resizesEnd, dayWidth, pointerId: e.pointerId, taskId: parseInt(bar.dataset.dragTaskId, 10),
            startX: e.clientX, startScrollLeft: scroll.scrollLeft, days: 0, notified: false,
        };
        bar.setPointerCapture(e.pointerId);
        scroll.classList.add('is-bar-dragging');
        scroll.classList.toggle('is-bar-resizing', resizesEnd);
        document.addEventListener('keydown', onKeyDown, true);
    };

    const onMove = (e) => {
        if (!drag || e.pointerId !== drag.pointerId) return;
        const distance = e.clientX - drag.startX + scroll.scrollLeft - drag.startScrollLeft;
        // -0 は .NET の int に変換できないため 0 にそろえる
        const days = Math.round(distance / drag.dayWidth) || 0;
        if (days === drag.days) return;
        drag.days = days;
        drag.notified = true;
        dotNetRef.invokeMethodAsync('NotifyBarDragging', drag.taskId, days, drag.resizesEnd);
    };

    const onUp = (e) => {
        if (!drag || e.pointerId !== drag.pointerId) return;
        const { notified, taskId, days, resizesEnd } = finish();
        if (notified) dotNetRef.invokeMethodAsync('NotifyBarDropped', taskId, days, resizesEnd);
    };

    const onCancel = (e) => {
        if (drag && e.pointerId === drag.pointerId) cancel();
    };

    rows.addEventListener('pointerdown', onDown);
    rows.addEventListener('pointermove', onMove);
    rows.addEventListener('pointerup', onUp);
    rows.addEventListener('pointercancel', onCancel);
    return () => {
        if (drag) finish();
        rows.removeEventListener('pointerdown', onDown);
        rows.removeEventListener('pointermove', onMove);
        rows.removeEventListener('pointerup', onUp);
        rows.removeEventListener('pointercancel', onCancel);
    };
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
 * 並び替え・バーのドラッグ・タスク一覧のクリック・スプリッター・横スクロールバーのイベントを破棄する。
 * @param {HTMLElement} root GanttView のルート要素
 */
export function dispose(root) {
    cleanups.get(root)?.();
    cleanups.delete(root);
}
