namespace WBSync.Enums;

/// <summary>複数プロジェクトをまとめて表示する画面。左メニューで行き来する。</summary>
public enum CrossProjectPage
{
    /// <summary>横断ビュー。</summary>
    Gantt,

    /// <summary>横断稼働時間カレンダー。</summary>
    WorkloadCalendar,
}

/// <summary><see cref="CrossProjectPage"/> の拡張メソッド。</summary>
public static class CrossProjectPageExtensions
{
    /// <summary>左メニューに表示する名前を取得する。</summary>
    /// <param name="page">画面。</param>
    /// <returns>表示名。</returns>
    public static string ToDisplayName(this CrossProjectPage page) => page switch
    {
        CrossProjectPage.Gantt => "横断ビュー",
        CrossProjectPage.WorkloadCalendar => "横断稼働カレンダー",
        _ => throw new ArgumentOutOfRangeException(nameof(page), page, null),
    };

    /// <summary>左メニューに表示するアイコンの名前を取得する。</summary>
    /// <param name="page">画面。</param>
    /// <returns>Bootstrap Icons の <c>bi-</c> を除いた名前。</returns>
    public static string ToIconName(this CrossProjectPage page) => page switch
    {
        CrossProjectPage.Gantt => "layers",
        CrossProjectPage.WorkloadCalendar => "calendar3-range",
        _ => throw new ArgumentOutOfRangeException(nameof(page), page, null),
    };

    /// <summary>画面のURLを取得する。</summary>
    /// <param name="page">画面。</param>
    /// <returns>URL（各画面の <c>@page</c> と一致させる）。</returns>
    public static string ToUrl(this CrossProjectPage page) => page switch
    {
        CrossProjectPage.Gantt => "/cross-project",
        CrossProjectPage.WorkloadCalendar => "/cross-project-workload",
        _ => throw new ArgumentOutOfRangeException(nameof(page), page, null),
    };
}
