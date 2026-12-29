using Microsoft.AspNetCore.Components;
using WBSync.Models;

namespace WBSync.Components.Layout;

/// <summary>
/// 左メニューの枠。ガントチャート画面（<see cref="ProjectSidebar"/>）と横断ビュー・横断稼働時間カレンダー（<see cref="CrossProjectSidebar"/>）で共通に使う。
/// 項目は <see cref="SidebarItem"/> で渡す。閉じている間はアイコンだけを表示する。
/// </summary>
public partial class Sidebar
{
    /// <summary>開閉の状態を <see cref="SidebarItem"/> に渡すときの名前。</summary>
    internal const string IsExpandedCascadeName = "SidebarIsExpanded";

    /// <summary>開閉の状態を保存するキー。左メニューを持つ全画面で共通。</summary>
    private const string IsExpandedPreferenceKey = "Sidebar.IsExpanded";

    /// <summary>上部に並べるメニュー項目。</summary>
    [Parameter, EditorRequired] public RenderFragment? Items { get; set; }

    /// <summary>下端に並べるメニュー項目。</summary>
    [Parameter] public RenderFragment? Footer { get; set; }

    /// <summary>進捗の欄の見出し。</summary>
    [Parameter] public string ProgressTitle { get; set; } = string.Empty;

    /// <summary>進捗の一覧（表示順）。空の場合と、メニューが閉じている間は進捗の欄を表示しない。</summary>
    [Parameter] public IReadOnlyList<ProgressItem> Progresses { get; set; } = [];

    /// <summary>メニューが開いているか。保存がない場合は閉じた状態にする。</summary>
    private bool _isExpanded = Preferences.Default.Get(IsExpandedPreferenceKey, false);

    /// <summary>開閉ボタンの操作の名前。</summary>
    private string ToggleLabel => _isExpanded ? "メニューを閉じる" : "メニューを開く";

    /// <summary>メニューの開閉を切り替え、状態を保存する。</summary>
    private void ToggleExpanded()
    {
        _isExpanded = !_isExpanded;
        Preferences.Default.Set(IsExpandedPreferenceKey, _isExpanded);
    }
}
