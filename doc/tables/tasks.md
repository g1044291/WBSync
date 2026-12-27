---
type: SQLite Table
title: tasks
description: タスク。階層構造（親子関係）とFS依存関係（先行・後続）を持つ。
tags: [db, task]
resource: ../../src/WBSync/Models/WbsTask.cs
---

# tasks（タスク）

| カラム名 | 型 | NULL | デフォルト | 説明 |
|----------|----|------|------------|------|
| id | INTEGER | NOT NULL | AUTOINCREMENT | PK |
| project_id | INTEGER | NOT NULL | - | FK → [projects](projects.md).id |
| parent_id | INTEGER | NULL | - | FK → tasks.id。NULL = ルートタスク |
| predecessor_id | INTEGER | NULL | - | FK → tasks.id。依存タスク（FS）。NULL = 依存なし |
| assignee_id | INTEGER | NULL | - | FK → [assignees](assignees.md).id。親タスクにも設定可（未設定時のみ NULL、後述） |
| name | TEXT | NOT NULL | - | タスク名 |
| work_days | REAL | NULL | - | 見積工数（人日）。親タスクにも設定可（未設定時のみ NULL、後述） |
| planned_work_days | REAL | NULL | - | 予定工数（人日）。見積工数 ÷ 担当者の生産性係数で自動計算し、手動変更もできる。スケジュール計算・工数管理の基準値。親タスクにも設定可（未設定時のみ NULL、後述） |
| start_date | TEXT | NULL | - | 開始日（YYYY-MM-DD）。親タスクは NULL（後述） |
| end_date | TEXT | NULL | - | 終了日（YYYY-MM-DD）。親タスクは NULL（後述） |
| status | TEXT | NOT NULL | '未着手' | ステータス（後述のCHECK制約参照） |
| progress | INTEGER | NOT NULL | 0 | 進捗率（0〜100） |
| notes | TEXT | NULL | - | 備考 |
| sort_order | INTEGER | NOT NULL | 0 | 同一階層内での表示順 |
| created_at | TEXT | NOT NULL | DATETIME('now', 'localtime') | 作成日時 |
| updated_at | TEXT | NOT NULL | DATETIME('now', 'localtime') | 更新日時 |

## 制約

* `project_id` → `projects.id` ON DELETE CASCADE
* `parent_id` → `tasks.id` ON DELETE CASCADE（親タスク削除時に子タスクも再帰的に削除）
* `predecessor_id` → `tasks.id` ON DELETE SET NULL（依存先タスク削除時は依存関係を解除）
* `assignee_id` → `assignees.id` ON DELETE SET NULL（担当者削除時はNULLに）
* `status` CHECK: `status IN ('未着手', '進行中', '完了', '保留')`
* `progress` CHECK: `progress >= 0 AND progress <= 100`

`status` はアプリ側では enum `WbsTaskStatus`（[src/WBSync/Enums/WbsTaskStatus.cs](../../src/WBSync/Enums/WbsTaskStatus.cs)、`NotStarted` / `InProgress` / `Completed` / `OnHold`）として扱い、EF Core の値変換（`HasConversion`）で DB には上記の日本語文字列を保存する。画面の表示名も同じ日本語文字列（`ToDisplayName()`）で一元的に取得する。

## DDL

```sql
CREATE TABLE IF NOT EXISTS tasks (
    id             INTEGER PRIMARY KEY AUTOINCREMENT,
    project_id     INTEGER NOT NULL  REFERENCES projects(id)  ON DELETE CASCADE,
    parent_id      INTEGER           REFERENCES tasks(id)     ON DELETE CASCADE,
    predecessor_id INTEGER           REFERENCES tasks(id)     ON DELETE SET NULL,
    assignee_id    INTEGER           REFERENCES assignees(id) ON DELETE SET NULL,
    name           TEXT    NOT NULL,
    work_days      REAL,
    planned_work_days REAL,
    start_date     TEXT,
    end_date       TEXT,
    status         TEXT    NOT NULL DEFAULT '未着手'
                           CHECK (status IN ('未着手', '進行中', '完了', '保留')),
    progress       INTEGER NOT NULL DEFAULT 0
                           CHECK (progress >= 0 AND progress <= 100),
    notes          TEXT,
    sort_order     INTEGER NOT NULL DEFAULT 0,
    created_at     TEXT    NOT NULL DEFAULT (DATETIME('now', 'localtime')),
    updated_at     TEXT    NOT NULL DEFAULT (DATETIME('now', 'localtime'))
);
```

## インデックス

| インデックス名 | カラム | 用途 |
|---------------|--------|------|
| idx_tasks_project_id | project_id | プロジェクト別タスク取得 |
| idx_tasks_parent_id | parent_id | 子タスク一覧取得 |
| idx_tasks_predecessor_id | predecessor_id | 後続タスク検索（再計算時） |

## 親タスクの日付について（DBに保存しない）

子タスクを持つタスク（親タスク）の `start_date` / `end_date` はDBに保存せず NULL とする。
表示時はアプリケーション側で子タスクの日付から動的に計算する。

| 項目 | 計算ロジック |
|------|-------------|
| 親タスクの開始日 | 直接の子タスクの `start_date` の最小値 |
| 親タスクの終了日 | 直接の子タスクの `end_date` の最大値 |

## 親タスク自身の工数・担当者について

`start_date` / `end_date` と異なり、`work_days`（見積工数）・`planned_work_days`（予定工数）・`assignee_id`（担当者）は親タスクでも DB に保存できる（[タスク編集モーダル](../screens/task-edit-modal.md)から入力可能）。

* 未設定（NULL）の親タスクは、従来通り子孫タスクからの動的集計値を表示する
* 値が設定されている親タスクは、[工数管理画面](../screens/effort-management.md)で集計値ではなく自身の値を優先表示する（[../requirements/effort-management.md](../requirements/effort-management.md) 参照）

## 親タスクの見積工数超過の警告

親タスク自身に `work_days`（見積工数）が設定されている場合、直接の子タスクの `work_days` 合計と比較する。
子の合計が親の `work_days` を上回る場合、WBS画面の親タスク行に警告アイコンを表示する（DBへの保存は行わない、表示時の動的判定）。
親タスクの `work_days` が未設定の場合は警告判定を行わない。

## 再計算の伝播

後続タスクの `start_date` 計算には前タスクの `end_date` のみを使用するため、タスク保存時に保存前後で `end_date` に変化がない場合（`start_date` のみの変更を含む）、後続タスクへの再計算処理自体を行わない。

変化がある場合、後続タスクの再計算は以下の手順でアプリケーションが実施する：

1. 変更されたタスクの `predecessor_id` を持つタスクを `idx_tasks_predecessor_id` で検索
2. 該当タスクの `start_date` を「前タスクの `end_date` の翌稼働日」に更新
3. 該当タスクに既存の `start_date` / `end_date` がある場合、その期間（日数）を維持したまま `end_date` をずらす（`work_days` からの再計算は行わない）。既存の日付がない場合のみ、新 `start_date` + `planned_work_days`（未設定なら `work_days`。稼働日カウント）で `end_date` を算出する
4. そのタスクを前タスクとして持つタスクに再帰的に同処理を適用

稼働日判定の優先順序は [../requirements/holiday-settings.md](../requirements/holiday-settings.md) を参照。

## 関連

* 親テーブル: [projects](projects.md), [assignees](assignees.md)
* 自己参照: `parent_id`（階層構造）, `predecessor_id`（FS依存関係）
* 参照元: [work_logs](work_logs.md)（`task_id` で参照）, [task_tags](task_tags.md)（`task_id` で参照。タグの付与情報）
* 要件: [../requirements/task-management.md](../requirements/task-management.md), [../requirements/schedule-calculation.md](../requirements/schedule-calculation.md), [../requirements/effort-management.md](../requirements/effort-management.md)
* 画面: [ガントチャート](../screens/gantt-chart.md), [タスク編集モーダル](../screens/task-edit-modal.md), [工数管理](../screens/effort-management.md), [横断ビュー](../screens/cross-project-view.md)
* DDL・ER図・インデックス: [index.md](index.md)
