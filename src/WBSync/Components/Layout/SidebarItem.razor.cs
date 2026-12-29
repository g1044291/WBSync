using Microsoft.AspNetCore.Components;

namespace WBSync.Components.Layout;

/// <summary>
/// 左メニュー（<see cref="SidebarLayout"/>）の項目。メニューが閉じている間はアイコンだけを表示し、項目名はツールチップで示す。
/// 見た目は <see cref="SidebarLayout"/> のCSSで定める。
/// </summary>
public partial class SidebarItem
{
    /// <summary>左メニューが開いているか。<see cref="SidebarLayout"/> から受け取る。</summary>
    [CascadingParameter(Name = SidebarLayout.IsExpandedCascadeName)] public bool IsExpanded { get; set; }

    /// <summary>アイコン名（Bootstrap Icons の <c>bi-</c> を除いた名前）。</summary>
    [Parameter, EditorRequired] public string Icon { get; set; } = string.Empty;

    /// <summary>項目名。</summary>
    [Parameter, EditorRequired] public string Label { get; set; } = string.Empty;

    /// <summary>表示中の画面の項目か。該当する場合は強調表示する。</summary>
    [Parameter] public bool IsCurrent { get; set; }

    /// <summary>メニューが閉じている間、項目ごと隠すか。</summary>
    [Parameter] public bool HideWhenCollapsed { get; set; }

    /// <summary>項目が押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback OnClick { get; set; }
}
