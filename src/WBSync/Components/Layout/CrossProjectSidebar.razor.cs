using Microsoft.AspNetCore.Components;
using WBSync.Models;

namespace WBSync.Components.Layout;

/// <summary>アプリ全体の設定と、選択中のプロジェクトの進捗を表示する左メニュー。横断ビューで使う。</summary>
public partial class CrossProjectSidebar
{
    /// <summary>選択中のプロジェクトごとの進捗。空の場合は進捗の欄を表示しない。</summary>
    [Parameter] public IReadOnlyList<ProgressItem> Projects { get; set; } = [];

    /// <summary>「休日設定」が押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback OnHolidaySettings { get; set; }

    /// <summary>「担当者設定」が押されたときに呼ばれる。</summary>
    [Parameter] public EventCallback OnAssigneeSettings { get; set; }
}
