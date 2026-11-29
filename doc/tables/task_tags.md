---
type: SQLite Table
title: task_tags
description: タスクとタグの中間テーブル。1タスクに複数タグ、1タグを複数タスクに付与できる。
tags: [db, task, tag]
resource: ../../src/WBSync/Models/TaskTag.cs
---

# task_tags（タスク・タグ関連）

| カラム名 | 型 | NULL | デフォルト | 説明 |
|----------|----|------|------------|------|
| task_id | INTEGER | NOT NULL | - | PK・FK → [tasks](tasks.md).id |
| tag_id | INTEGER | NOT NULL | - | PK・FK → [tags](tags.md).id |

## 制約

* 主キー: `(task_id, tag_id)`（同じタスクに同じタグを重複付与できない）
* `task_id` → `tasks.id` ON DELETE CASCADE（タスク削除時に付与情報も削除。子タスクの連鎖削除でも同様）
* `tag_id` → `tags.id` ON DELETE CASCADE（タグ削除時に付与情報も削除）
* 親タスク・リーフタスクのどちらにも付与できる

## DDL

```sql
CREATE TABLE IF NOT EXISTS task_tags (
    task_id INTEGER NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
    tag_id  INTEGER NOT NULL REFERENCES tags(id)  ON DELETE CASCADE,
    PRIMARY KEY (task_id, tag_id)
);
```

## インデックス

| インデックス名 | カラム | 用途 |
|---------------|--------|------|
| PK_task_tags | task_id, tag_id | タスク別の付与タグ取得 |
| idx_task_tags_tag_id | tag_id | タグ別の付与タスク取得・未使用タグ判定 |

## 関連

* 親テーブル: [tasks](tasks.md), [tags](tags.md)
* 要件: [../requirements/task-management.md](../requirements/task-management.md)
* 画面: [タスク編集モーダル](../screens/task-edit-modal.md), [ガントチャート](../screens/gantt-chart.md)
* DDL・ER図: [index.md](index.md)
