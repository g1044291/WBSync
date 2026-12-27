using Microsoft.AspNetCore.Components;
using WBSync.Helpers;

namespace WBSync.Components.Shared;

/// <summary>
/// 表示するプロジェクトのチェックボックスと、その下の内容。横断ビューと横断稼働時間カレンダーで共通に使う。
/// 選べるプロジェクトがない・1件も選択していない場合は、内容の代わりにメッセージを表示する。
/// </summary>
public partial class ProjectSelectionPanel
{
    /// <summary>プロジェクトの選択状態。</summary>
    [Parameter, EditorRequired] public ProjectSelection Selection { get; set; } = null!;

    /// <summary>選択状態を切り替えて保存した後に呼ばれる。</summary>
    [Parameter] public EventCallback OnChanged { get; set; }

    /// <summary>プロジェクトを1件以上選択しているときに表示する内容。</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>プロジェクトの選択状態を切り替え、画面に通知する。</summary>
    /// <param name="projectId">対象プロジェクトID。</param>
    /// <returns>非同期処理のタスク。</returns>
    private Task ToggleAsync(int projectId)
    {
        Selection.Toggle(projectId);
        return OnChanged.InvokeAsync();
    }
}
