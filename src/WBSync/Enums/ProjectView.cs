namespace WBSync.Enums;

/// <summary>ガントチャート画面の中央のカードに表示する内容。左メニューで切り替える。</summary>
public enum ProjectView
{
    /// <summary>ガントチャート。画面を開いたときの初期表示。</summary>
    Gantt,

    /// <summary>ダッシュボード。</summary>
    Dashboard,

    /// <summary>工数管理。</summary>
    Effort,

    /// <summary>担当者別稼働時間カレンダー。</summary>
    WorkloadCalendar,
}

/// <summary><see cref="ProjectView"/> の拡張メソッド。</summary>
public static class ProjectViewExtensions
{
    /// <summary>左メニューに表示する名前を取得する。</summary>
    /// <param name="view">表示内容。</param>
    /// <returns>表示名。</returns>
    public static string ToDisplayName(this ProjectView view) => view switch
    {
        ProjectView.Gantt => "ガントチャート",
        ProjectView.Dashboard => "ダッシュボード",
        ProjectView.Effort => "工数管理",
        ProjectView.WorkloadCalendar => "稼働カレンダー",
        _ => throw new ArgumentOutOfRangeException(nameof(view), view, null),
    };

    /// <summary>左メニューに表示するアイコンの名前を取得する。</summary>
    /// <param name="view">表示内容。</param>
    /// <returns>Bootstrap Icons の <c>bi-</c> を除いた名前。</returns>
    public static string ToIconName(this ProjectView view) => view switch
    {
        ProjectView.Gantt => "bar-chart-steps",
        ProjectView.Dashboard => "speedometer2",
        ProjectView.Effort => "clock-history",
        ProjectView.WorkloadCalendar => "calendar3",
        _ => throw new ArgumentOutOfRangeException(nameof(view), view, null),
    };
}
