using Microsoft.AspNetCore.Components;
using WBSync.Models;

namespace WBSync.Components.Layout;

/// <summary>左メニュー（<see cref="SidebarLayout"/>）に表示する進捗の欄。見出しの下に、名前・進捗率・バーを1件ずつ並べる。</summary>
public partial class SidebarProgressList
{
    /// <summary>欄の見出し。</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = string.Empty;

    /// <summary>進捗の一覧（表示順）。空の場合は見出しも含めて表示しない。</summary>
    [Parameter, EditorRequired] public IReadOnlyList<ProgressItem> Items { get; set; } = [];
}
