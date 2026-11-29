using WBSync.Models;

namespace WBSync.Helpers;

/// <summary>ダッシュボードで担当者を色分け表示するための表示色を割り当てるユーティリティ。</summary>
internal static class AssigneeColorHelper
{
    /// <summary>担当者に順番に割り当てる表示色。担当者数が上回る場合は先頭から繰り返す。</summary>
    private static readonly string[] Palette =
    [
        "#3b82f6", // 青
        "#f59e0b", // 琥珀
        "#10b981", // 緑
        "#8b5cf6", // 紫
        "#ec4899", // ピンク
        "#14b8a6", // 青緑
        "#f97316", // オレンジ
        "#84cc16", // 黄緑
        "#6366f1", // 藍
        "#a16207", // 茶
    ];

    /// <summary>担当者が未設定・削除済みの実績に使う表示色。</summary>
    internal const string UnassignedColor = "#9ca3af";

    /// <summary>担当者が未設定・削除済みの実績の凡例名。</summary>
    internal const string UnassignedName = "担当者なし";

    /// <summary>
    /// 担当者の並び順に従って表示色を割り当てる。末尾に「担当者なし」の項目（担当者ID <see langword="null"/>）を加える。
    /// </summary>
    /// <param name="assignees">色を割り当てる担当者（ID・名前）。この順番でパレットの色を割り当てる。</param>
    /// <returns>担当者ごとの表示色。末尾は「担当者なし」。</returns>
    internal static List<AssigneeColor> BuildColors(IEnumerable<(int Id, string Name)> assignees)
    {
        var colors = assignees
            .Select((a, i) => new AssigneeColor(a.Id, a.Name, Palette[i % Palette.Length]))
            .ToList();
        colors.Add(new AssigneeColor(null, UnassignedName, UnassignedColor));
        return colors;
    }
}
