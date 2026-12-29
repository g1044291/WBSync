using Microsoft.AspNetCore.Components;
using WBSync.Enums;
using WBSync.Models;

namespace WBSync.Components.Layout;

/// <summary>
/// 複数プロジェクトをまとめて表示する画面の行き来・アプリ全体の設定・選択中のプロジェクトの進捗を表示する左メニュー。
/// 横断ビューと横断稼働時間カレンダーで使う。
/// </summary>
public partial class CrossProjectSidebar
{
    /// <summary>行き来できる画面の項目（表示順）。</summary>
    private static readonly CrossProjectPage[] _pages = [CrossProjectPage.Gantt, CrossProjectPage.WorkloadCalendar];

    /// <summary>表示中の画面。該当する項目を強調表示する。</summary>
    [Parameter, EditorRequired] public CrossProjectPage CurrentPage { get; set; }

    /// <summary>選択中のプロジェクトごとの進捗。空の場合は進捗の欄を表示しない。</summary>
    [Parameter] public IReadOnlyList<ProgressItem> ProjectProgresses { get; set; } = [];

    /// <summary>「休日設定」が押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback OnHolidaySettings { get; set; }

    /// <summary>「担当者設定」が押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback OnAssigneeSettings { get; set; }

    /// <summary>指定した画面へ遷移する。表示中の画面の場合は何もしない。</summary>
    /// <param name="page">遷移先の画面。</param>
    private void GoTo(CrossProjectPage page)
    {
        if (page != CurrentPage)
            Nav.NavigateTo(page.ToUrl());
    }
}
