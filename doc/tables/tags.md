---
type: SQLite Table
title: tags
description: タスクに付与するタグ。プロジェクト単位で管理し、同一プロジェクト内で名前は重複しない。
tags: [db, task, tag]
resource: ../../src/WBSync/Models/Tag.cs
---

# tags（タグ）

| カラム名 | 型 | NULL | デフォルト | 説明 |
|----------|----|------|------------|------|
| id | INTEGER | NOT NULL | AUTOINCREMENT | PK |
| project_id | INTEGER | NOT NULL | - | FK → [projects](projects.md).id |
| name | TEXT | NOT NULL | - | タグ名（前後の空白は除去して保存） |
| created_at | TEXT | NOT NULL | DATETIME('now', 'localtime') | 作成日時 |

## 制約

* `project_id` → `projects.id` ON DELETE CASCADE（プロジェクト削除時にタグも削除）
* `(project_id, name)` UNIQUE（同一プロジェクト内でタグ名は重複不可。大文字・小文字は区別する）

## DDL

```sql
CREATE TABLE IF NOT EXISTS tags (
    id         INTEGER PRIMARY KEY AUTOINCREMENT,
    project_id INTEGER NOT NULL REFERENCES projects(id) ON DELETE CASCADE,
    name       TEXT    NOT NULL,
    created_at TEXT    NOT NULL DEFAULT (DATETIME('now', 'localtime'))
);
```

## インデックス

| インデックス名 | カラム | 用途 |
|---------------|--------|------|
| idx_tags_project_name | project_id, name（UNIQUE） | プロジェクト内のタグ名重複防止・名前検索 |

## タグの作成・削除

* タグを管理する専用画面はなく、[タスク編集モーダル](../screens/task-edit-modal.md)でタスクのタグを保存する際に作成・削除する
* 保存時、プロジェクト内に存在しないタグ名は新規作成する
* 保存時、どのタスクにも付与されていないタグ（未使用タグ）はプロジェクトから削除する。タスク削除で未使用になったタグは、次にいずれかのタスクのタグを保存したときに削除される

## 関連

* 親テーブル: [projects](projects.md)
* 中間テーブル: [task_tags](task_tags.md)
* 要件: [../requirements/task-management.md](../requirements/task-management.md)
* 画面: [タスク編集モーダル](../screens/task-edit-modal.md), [ガントチャート](../screens/gantt-chart.md)
* DDL・ER図: [index.md](index.md)
