---
type: SQLite Table
title: global_assignees
description: アプリ全体で共有する担当者マスタ。
tags: [db, assignee]
resource: ../../src/WBSync/Models/GlobalAssignee.cs
---

# global_assignees（グローバル担当者マスタ）

| カラム名 | 型 | NULL | デフォルト | 説明 |
|----------|----|------|------------|------|
| id | INTEGER | NOT NULL | AUTOINCREMENT | PK |
| name | TEXT | NOT NULL | - | 担当者名 |
| productivity_coefficient | TEXT | NOT NULL | '0.0' | 生産性係数（decimal）。アプリ側で必ず値を設定する（初期値 1.0）。プロジェクトに担当者を追加するときの初期値。変更しても、追加済みのプロジェクト内担当者には反映しない |

## 制約

* `name` UNIQUE（重複登録を禁止）

## DDL

```sql
CREATE TABLE IF NOT EXISTS global_assignees (
    id   INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT    NOT NULL UNIQUE,
    productivity_coefficient TEXT NOT NULL DEFAULT '0.0'
);
```

## インデックス

| インデックス名 | カラム | 用途 |
|---------------|--------|------|
| idx_global_assignees_name | name | 名前重複チェック（UNIQUE） |

## 関連

* 参照元: [assignees](assignees.md)（`global_assignee_id` で参照。プロジェクト内担当者がグローバルマスタと紐付く場合に使用。NULL = プロジェクト専用担当者）
* 子テーブル: [global_assignee_holidays](global_assignee_holidays.md)（グローバル担当者の個人休日。紐付くプロジェクト内担当者の個人休日と稼働日判定時に合算される）
* 画面: [担当者設定モーダル](../screens/global-assignee-settings-modal.md), [グローバル担当者詳細](../screens/global-assignee-detail.md)
* DDL・ER図: [index.md](index.md)
