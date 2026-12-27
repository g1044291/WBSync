---
type: SQLite Table
title: projects
description: プロジェクト。スケジュール計算の起点となる開始日を持つ。
tags: [db, project]
resource: ../../src/WBSync/Models/Project.cs
---

# projects（プロジェクト）

| カラム名 | 型 | NULL | デフォルト | 説明 |
|----------|----|------|------------|------|
| id | INTEGER | NOT NULL | AUTOINCREMENT | PK |
| name | TEXT | NOT NULL | - | プロジェクト名 |
| start_date | TEXT | NOT NULL | - | 開始日（YYYY-MM-DD） |
| status | TEXT | NOT NULL | '未着手' | ステータス（後述のCHECK制約参照） |
| completed_at | TEXT | NULL | - | 完了日時（YYYY-MM-DD HH:MM:SS）。ステータスが完了のときのみ値を持つ |
| created_at | TEXT | NOT NULL | DATETIME('now', 'localtime') | 作成日時 |
| updated_at | TEXT | NOT NULL | DATETIME('now', 'localtime') | 更新日時 |

## 制約

* `status` CHECK: `status IN ('未着手', '進行中', '完了')`

## ステータスの扱い

`status` は一覧・横断ビューでの表示上の分類にのみ使うフラグで、ステータスによる操作制限は行わない（完了後もタスク編集・実績記録は可能）。遷移ルールは [プロジェクト管理: プロジェクトのステータス](../requirements/project-management.md#プロジェクトのステータス) を参照。

アプリ側では enum `ProjectStatus`（[src/WBSync/Enums/ProjectStatus.cs](../../src/WBSync/Enums/ProjectStatus.cs)、`NotStarted` / `InProgress` / `Completed`）として扱い、EF Core の値変換（`HasConversion`）で DB には上記の日本語文字列を保存する。画面の表示名も同じ日本語文字列（`ToDisplayName()`）で一元的に取得する。

| 操作 | status | completed_at |
|------|--------|--------------|
| 新規作成 | 未着手 | NULL |
| 実績（[work_logs](work_logs.md)）の記録時、未着手の場合のみ | 進行中 | 変更なし（NULL） |
| 手動で完了にする（[ガントチャート](../screens/gantt-chart.md)のメニュー） | 完了 | 操作日時 |
| 手動で再開する（[ガントチャート](../screens/gantt-chart.md)のメニュー） | 進行中 | NULL にクリア |

マイグレーション `AddProjectStatus` 適用時、既存プロジェクトは「未着手」とし、実績が1件以上記録されているプロジェクトのみ「進行中」に設定する。

## DDL

```sql
CREATE TABLE IF NOT EXISTS projects (
    id           INTEGER PRIMARY KEY AUTOINCREMENT,
    name         TEXT    NOT NULL,
    start_date   TEXT    NOT NULL,
    status       TEXT    NOT NULL DEFAULT '未着手'
                         CHECK (status IN ('未着手', '進行中', '完了')),
    completed_at TEXT,
    created_at   TEXT    NOT NULL DEFAULT (DATETIME('now', 'localtime')),
    updated_at   TEXT    NOT NULL DEFAULT (DATETIME('now', 'localtime'))
);
```

## 関連

* ステータス自動遷移の契機: [work_logs](work_logs.md)
* 子テーブル: [assignees](assignees.md)（`project_id` で参照、ON DELETE CASCADE）, [tasks](tasks.md)（`project_id` で参照、ON DELETE CASCADE）, [tags](tags.md)（`project_id` で参照、ON DELETE CASCADE）, [milestones](milestones.md)（`project_id` で参照、ON DELETE CASCADE）
* 要件: [../requirements/project-management.md](../requirements/project-management.md)
* 画面: [プロジェクト一覧](../screens/project-list.md), [プロジェクト作成モーダル](../screens/project-create-modal.md), [横断ビュー](../screens/cross-project-view.md)
* DDL・ER図: [index.md](index.md)
