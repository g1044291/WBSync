namespace WBSync.Models;

/// <summary>左メニューに表示するフェーズ（子タスクを持つ最上位タスク）の進捗。</summary>
/// <param name="Name">フェーズ名。</param>
/// <param name="Percent">進捗率（0〜100）。</param>
public sealed record PhaseProgress(string Name, int Percent);
