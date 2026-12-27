---
type: Table Set
title: DB設計
description: SQLiteテーブル定義一覧・ER図。各テーブルのカラム・制約・インデックスは個別ページを参照。
tags: [db]
resource: ../../src/WBSync/Data/AppDbContext.cs
---

# DB設計

## 概要

| 項目 | 内容 |
|------|------|
| DBMS | SQLite3 |
| 文字コード | UTF-8 |
| 日付型 | TEXT（ISO 8601形式 `YYYY-MM-DD`）|
| 日時型 | TEXT（ISO 8601形式 `YYYY-MM-DD HH:MM:SS`）|

> SQLiteは外部キー制約がデフォルト無効のため、接続時に必ず `PRAGMA foreign_keys = ON;` を実行すること。

各テーブルのページには、カラム・制約・インデックスとその意図を書く。DDLは載せない（同じ内容の二重管理になり、カラム追加時に更新が漏れやすいため）。実際の定義は `src/WBSync/Models/`・`AppDbContext`・`src/WBSync/Migrations/` を参照。

## テーブル一覧

| テーブル | 説明 |
|------------|------|
| [projects](projects.md) | プロジェクト |
| [global_assignees](global_assignees.md) | アプリ全体で共有する担当者マスタ |
| [assignees](assignees.md) | 担当者（プロジェクト内で管理） |
| [tasks](tasks.md) | タスク（階層構造・依存関係を含む） |
| [global_holidays](global_holidays.md) | アプリ全体の休日（祝日等） |
| [assignee_holidays](assignee_holidays.md) | 担当者個人の休日 |
| [global_assignee_holidays](global_assignee_holidays.md) | グローバル担当者の個人休日（プロジェクト側の個人休日と合算） |
| [work_logs](work_logs.md) | タスクへの日々の作業実績 |
| [tags](tags.md) | タスクに付与するタグ（プロジェクト単位） |
| [task_tags](task_tags.md) | タスクとタグの中間テーブル |
| [milestones](milestones.md) | プロジェクトのマイルストーン（期間を持たない節目の日付） |

## ER図

```mermaid
erDiagram
    global_assignees ||--o{ assignees : "referenced by"
    global_assignees ||--o{ global_assignee_holidays : "has"
    projects ||--o{ assignees : "has"
    projects ||--o{ tasks : "has"
    tasks    |o--o{ tasks : "parent_id / children"
    tasks    |o--o| tasks : "predecessor_id / FS dependency"
    assignees ||--o{ tasks : "assigned to"
    assignees ||--o{ assignee_holidays : "has"
    tasks    ||--o{ work_logs : "has"
    assignees |o--o{ work_logs : "recorded by"
    projects ||--o{ tags : "has"
    tasks    ||--o{ task_tags : "tagged with"
    tags     ||--o{ task_tags : "attached to"
    projects ||--o{ milestones : "has"
```

## アプリケーション実装メモ

### 日付・日時カラムとエンティティの型

日付カラム（`start_date` / `end_date` / `date`）はエンティティ上 `DateOnly`（NULL許容カラムは `DateOnly?`）、日時カラム（`created_at` / `updated_at` / `completed_at`）は `DateTime`（`completed_at` は `DateTime?`）で扱う。
DB の保存形式は上記「概要」の TEXT 形式のまま変えず、`AppDbContext.ConfigureConventions` で型ごとの値変換（`DbDateOnlyConverter` / `DbDateTimeConverter`）を一括設定して相互変換する。

* 日付はゼロ埋めの `YYYY-MM-DD` で保存するため、SQL 側の文字列比較・並び替えが日付順と一致する
* 日時は秒単位（`YYYY-MM-DD HH:MM:SS`）に揃えて保存する（秒未満は切り捨て）
* 画面表示・CSV入出力など外部との文字列変換は、その境界（表示用フォーマット・CSVパース）でのみ行う

### updated_at の更新

SQLiteには `ON UPDATE` トリガーがないため、`updated_at` はアプリケーション側（クエリ実行時）で明示的に更新する。

再計算の伝播は [tasks.md](tasks.md)、稼働日の判定は [../requirements/holiday-settings.md](../requirements/holiday-settings.md) を参照。

## 関連

* 要件: [../requirements/index.md](../requirements/index.md)
* 画面: [../screens/index.md](../screens/index.md)
