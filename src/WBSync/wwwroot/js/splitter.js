// ガントチャート用の関数（並び替え・スプリッター等）は Components/Gantt/GanttView.razor.js に移動済み。

window.centerHorizontalScroll = (elementId, targetPx) => {
    const el = document.getElementById(elementId);
    if (!el) return;
    el.scrollLeft = Math.max(0, targetPx - el.clientWidth / 2);
};

// コンテナ内の子要素が縦方向の中央に来るよう、コンテナ自身だけを縦スクロールする（ページ全体はスクロールしない）。
// 子要素がない場合、または内容がすべて表示領域に収まる場合は何もしない。
window.centerChildVertically = (container, selector) => {
    if (!container || container.scrollHeight <= container.clientHeight) return;
    const child = container.querySelector(selector);
    if (!child) return;
    const offsetTop = child.getBoundingClientRect().top - container.getBoundingClientRect().top + container.scrollTop;
    container.scrollTop = Math.max(0, offsetTop + child.offsetHeight / 2 - container.clientHeight / 2);
};
