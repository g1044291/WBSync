using Microsoft.AspNetCore.Components;
using WBSync.Models;

namespace WBSync.Components.Layout;

/// <summary>
/// 左メニューの枠。ガントチャート画面（<see cref="ProjectSidebar"/>）と横断ビュー・横断稼働時間カレンダー（<see cref="CrossProjectSidebar"/>）で共通に使う。
/// 項目は <c>sidebar-item</c> クラスの <c>button</c> で渡す（表示中の画面の項目には <c>is-current</c> を付ける）。
/// </summary>
public partial class Sidebar
{
    /// <summary>上部に並べるメニュー項目。</summary>
    [Parameter, EditorRequired] public RenderFragment? Items { get; set; }

    /// <summary>下端に並べるメニュー項目。</summary>
    [Parameter] public RenderFragment? Footer { get; set; }

    /// <summary>進捗の欄の見出し。</summary>
    [Parameter] public string ProgressTitle { get; set; } = string.Empty;

    /// <summary>進捗の一覧（表示順）。空の場合は進捗の欄を表示しない。</summary>
    [Parameter] public IReadOnlyList<ProgressItem> Progresses { get; set; } = [];
}
