namespace WBSync.Models;

/// <summary>先行タスクの終了日以前に開始日が設定されている（依存関係を破っている）ことを表す。</summary>
/// <param name="PredecessorName">先行タスク名。</param>
/// <param name="PredecessorEnd">先行タスクの表示上の終了日。</param>
public sealed record PredecessorConflict(string PredecessorName, DateOnly PredecessorEnd)
{
    /// <summary>画面に表示する説明文。</summary>
    public string Message => $"開始日が先行タスク「{PredecessorName}」の終了日（{PredecessorEnd:M/d}）以前になっています";
}
