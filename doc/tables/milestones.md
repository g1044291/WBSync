---
type: SQLite Table
title: milestones
description: プロジェクトのマイルストーン（リリース日・レビュー日など、期間を持たない節目の日付）。タスクとの依存関係は持たない。
tags: [db, project, milestone]
resource: ../../src/WBSync/Models/Milestone.cs
---

# milestones（マイルストーン）

| カラム名 | 型 | NULL | デフォルト | 説明 |
|----------|----|------|------------|------|
| id | INTEGER | NOT NULL | AUTOINCREMENT | PK |
| project_id | INTEGER | NOT NULL | - | FK → [projects](projects.md).id |
| name | TEXT | NOT NULL | - | マイルストーン名（前後の空白は除去して保存。空欄不可） |
| date | TEXT | NOT NULL | - | マイルストーンの日付（`YYYY-MM-DD`） |
| created_at | TEXT | NOT NULL | DATETIME('now', 'localtime') | 作成日時 |
| updated_at | TEXT | NOT NULL | DATETIME('now', 'localtime') | 更新日時 |

## 制約

* `project_id` → `projects.id` ON DELETE CASCADE（プロジェクト削除時にマイルストーンも削除）
* 名前・日付の重複は許可する（同じ日に複数のマイルストーンを登録できる）

## DDL

```sql
CREATE TABLE IF NOT EXISTS milestones (
    id         INTEGER PRIMARY KEY AUTOINCREMENT,
    project_id INTEGER NOT NULL REFERENCES projects(id) ON DELETE CASCADE,
    name       TEXT    NOT NULL,
    date       TEXT    NOT NULL,
    created_at TEXT    NOT NULL DEFAULT (DATETIME('now', 'localtime')),
    updated_at TEXT    NOT NULL DEFAULT (DATETIME('now', 'localtime'))
);
```

## インデックス

| インデックス名 | カラム | 用途 |
|---------------|--------|------|
| idx_milestones_project_id | project_id | プロジェクト単位の一覧取得 |

## 補足

* 一覧は日付順（同日は登録順）で取得する
* タスクとの依存関係は持たず、[スケジュール再計算](../requirements/schedule-calculation.md)には影響しない
* 追加・編集・削除は[ガントチャート](../screens/gantt-chart.md)の左メニュー「マイルストーン」から開く管理モーダルで行う

## 関連

* 親テーブル: [projects](projects.md)
* 要件: [../requirements/project-management.md](../requirements/project-management.md#マイルストーン)
* 画面: [ガントチャート](../screens/gantt-chart.md)
* DDL・ER図: [index.md](index.md)
