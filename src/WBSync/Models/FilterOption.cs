namespace WBSync.Models;

/// <summary>チェックで選ぶフィルターの選択肢。</summary>
/// <typeparam name="TValue">選択肢の値の型。</typeparam>
/// <param name="Value">選択肢の値。</param>
/// <param name="Label">表示名。</param>
public sealed record FilterOption<TValue>(TValue Value, string Label);
