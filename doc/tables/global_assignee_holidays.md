---
type: SQLite Table
title: global_assignee_holidays
description: グローバル担当者の個人休日。連携しているプロジェクト内担当者の個人休日とライブで合算される。
tags: [db, holiday, assignee]
resource: ../../src/WBSync/Models/GlobalAssigneeHoliday.cs
---

# global_assignee_holidays（グローバル担当者個人休日）

| カラム名 | 型 | NULL | デフォルト | 説明 |
|----------|----|------|------------|------|
| id | INTEGER | NOT NULL | AUTOINCREMENT | PK |
| global_assignee_id | INTEGER | NOT NULL | - | FK → [global_assignees](global_assignees.md).id |
| date | TEXT | NOT NULL | - | 休日の日付（YYYY-MM-DD） |
| memo | TEXT | NULL | - | メモ（例：有給休暇） |

## 制約

* `global_assignee_id` → `global_assignees.id` ON DELETE CASCADE（グローバル担当者削除時に個人休日も削除）
* UNIQUE(`global_assignee_id`, `date`)（同一グローバル担当者の同日重複を禁止）

## DDL

```sql
CREATE TABLE IF NOT EXISTS global_assignee_holidays (
    id                 INTEGER PRIMARY KEY AUTOINCREMENT,
    global_assignee_id INTEGER NOT NULL REFERENCES global_assignees(id) ON DELETE CASCADE,
    date               TEXT    NOT NULL,
    memo               TEXT,
    UNIQUE (global_assignee_id, date)
);
```

## インデックス

| インデックス名 | カラム | 用途 |
|---------------|--------|------|
| idx_global_assignee_holidays_global_assignee_date | global_assignee_id, date | 重複チェック（UNIQUE）・グローバル担当者別休日取得 |

## 稼働日判定での扱い

プロジェクト内担当者（[assignees](assignees.md)）が `global_assignee_id` で本テーブルの親と紐付いている場合、稼働日判定ではプロジェクト側の [assignee_holidays](assignee_holidays.md) と本テーブルの休日を **和集合** として扱う（コピーはせず、常にライブで合算する）。連携解除（`global_assignee_id = NULL`）すると合算されなくなる。詳細は [../requirements/holiday-settings.md](../requirements/holiday-settings.md) を参照。

## 関連

* 親テーブル: [global_assignees](global_assignees.md)
* 合算対象: [assignee_holidays](assignee_holidays.md)
* 要件: [../requirements/holiday-settings.md](../requirements/holiday-settings.md), [../requirements/assignee-management.md](../requirements/assignee-management.md)
* 画面: [グローバル担当者詳細](../screens/global-assignee-detail.md)
* DDL・ER図: [index.md](index.md)
