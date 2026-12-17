namespace WBSync.Enums;

/// <summary>ガントチャートのグループ行（タスク以外の行）の種別。</summary>
public enum GanttGroupRowKind
{
    /// <summary>プロジェクト見出し行（横断ビュー）。</summary>
    ProjectHeader,

    /// <summary>「タスクが登録されていません」等のメッセージ行。</summary>
    Message
}
