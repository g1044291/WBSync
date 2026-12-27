namespace WBSync.Models;

/// <summary>左メニューに表示する進捗1件（ガントチャート画面ではフェーズ、横断ビューではプロジェクト）。</summary>
/// <param name="Name">フェーズ名またはプロジェクト名。</param>
/// <param name="Percent">進捗率（0〜100）。</param>
public sealed record ProgressItem(string Name, int Percent);
