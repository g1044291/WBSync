# CLAUDE.md

このファイルは、このリポジトリ内のコードを扱う際、Claude Code (claude.ai/code) に指針を提供するものです。

## プロジェクト概要

WBSync は、工数（人日）ベースでスケジュールを自動生成するWBS作成機能と、日々の実績（work_logs）を記録して予定との差分・遅延を可視化する工数管理機能を併せ持つデスクトップアプリ。  
**単一ユーザー、Windows専用、〜100タスク規模**を前提とした軽量ツール。

## ビルド・実行

```powershell
# Windowsターゲットでビルド
dotnet build src/WBSync/WBSync.csproj -f net10.0-windows10.0.19041.0

# デバッグ実行
dotnet run --project src/WBSync/WBSync.csproj -f net10.0-windows10.0.19041.0

# EF Core マイグレーション追加
dotnet ef migrations add <MigrationName> --project src/WBSync

# マイグレーション適用（手動）
dotnet ef database update --project src/WBSync
```

> アプリ起動時に `MigrateAsync()` を呼んでマイグレーションを自動適用する設計。

## ディレクトリ構成

```
src/WBSync/
├── Components/        # Razor コンポーネント（画面・共通部品）
├── Data/              # AppDbContext
├── Enums/             # 列挙型（ステータス・画面の表示モード等）と表示名取得用の拡張メソッド
├── Models/            # EF Core エンティティクラス、および画面用ViewModel（DB非対応の表示専用モデル）
├── Repositories/      # リポジトリパターンのデータアクセス層
├── Services/          # ビジネスロジック（スケジュール計算等）
├── Platforms/Windows/ # Windows固有エントリーポイント
└── MauiProgram.cs     # DIコンテナ設定・アプリ起動
```

**名前空間**: フォルダに対応した階層（`WBSync.Models`, `WBSync.Enums`, `WBSync.Data`, `WBSync.Repositories`, `WBSync.Services`）。  
**エンティティのクラス名**: `System.Threading.Tasks.Task` との衝突を避けるため、タスクエンティティは `WbsTask` とする。  
**ステータスのenum**: プロジェクト／タスクのステータスは `ProjectStatus` / `WbsTaskStatus`（`System.Threading.Tasks.TaskStatus` との衝突回避）で扱い、DB には EF Core の値変換で日本語文字列（未着手 / 進行中 / 完了 / 保留）を保存する。コード中にステータスの日本語リテラルを直書きせず、表示名は `ToDisplayName()` で取得する。  
**Models内のViewModel**: DBに対応しない画面専用モデル（例: `StatusMessage`）は `internal` にし、EF Coreエンティティ（`public`）と区別する。ただし Razor コンポーネントは常に `public` クラスとして生成されるため、コンポーネントの `[Parameter]` に渡す型（例: `TaskNode`, `ChartColumn`, `GanttRowItem`, `ChartScale`）は `public` にする。

## アーキテクチャの要点

- DBアクセスはすべてEF Core経由（生SQLなし）
- SQLite接続時は必ず `PRAGMA foreign_keys = ON;` を実行（EF Core の `OnConfiguring` またはマイグレーションで設定）
- D&D並び替えは SortableJS を JS Interop 経由で使用

### 親タスクの日付（DBに保存しない）

子タスクを持つ親タスクの `start_date` / `end_date` はDBに保存せずNULL。表示時に子タスクから動的計算する。詳細: `doc/tables/tasks.md`

### スケジュール再計算

**後続タスクが手動で開始日を変更済みであっても、再計算で上書きする。**  
詳細: `doc/requirements/schedule-calculation.md`, `doc/tables/tasks.md`

### 稼働日判定の優先順序

稼働日判定の優先順序は `doc/requirements/holiday-settings.md` を参照。

## コーディング規約

C#コーディング規約は `.claude/rules/csharp-style.md` を参照。

## ツール使用

- シェルコマンドは `&&` / `||` / `;` で連結せず、1コマンドずつ個別のツール呼び出しで実行する
- `|`（パイプ）と `>`（リダイレクト）は単一コマンド内の使用はOK（例: `git log | head -10`）

## タスク管理

タスク・バックログは **GitHub Issues** で管理する。

Issue を作成するときは `/create-issue` スキル（`.claude/skills/create-issue/`）に従う。

## 完了の定義

作業完了（コミット・PR作成）の前に、以下をすべて満たしていることを確認し、結果を報告する。

1. **ビルドが通る**: `dotnet build src/WBSync/WBSync.csproj -f net10.0-windows10.0.19041.0` がエラーなしで完了する。今回の変更で増えた重大な警告（null参照・未使用の非同期呼び出し等）が残っていない。
2. **ドキュメント更新漏れがない**: `git diff --name-only origin/main...HEAD`（未コミット分は `git status`）で変更ファイルを洗い出し、以下に該当する場合は対応する doc を更新済みであること。更新不要と判断した場合はその理由を報告する。
   | 変更内容 | 更新対象 |
   |---------|---------|
   | 画面（`Components/`）のレイアウト・操作・表示項目 | `doc/screens/` |
   | 仕様・計算ロジック（`Services/`, `Helpers/` 等） | `doc/requirements/` |
   | エンティティ・マイグレーション（`Models/`, `Migrations/`） | `doc/tables/` |
3. **PR本文に `Closes #N`** を記載する（マージ時にIssueを自動クローズするため）。

画面の動作確認（受け入れ条件の確認）は人間が行う。PR本文にIssueの受け入れ条件をチェックリストとして転記する。

## ブランチ・コミット・PR

ブランチ作成・コミット・PR作成時は [CONTRIBUTING.md](CONTRIBUTING.md) を参照。

**チケット（Issue）対応を始めるときは、原則リモートの最新 `main` からブランチを切る。**
`git fetch` してから `origin/main` を基点に作業ブランチを作成すること（例: `git fetch origin` → `git switch -c feature/xxx origin/main --no-track`）。
`--no-track` を付け、作業ブランチの upstream を `origin/main` にしない（`git pull` が `main` を誤ってマージするのを防ぐ）。
ただし「同じブランチで作業して」など明示的な指示がある場合はそれに従う。
**worktree（Claude Desktop のセッション用作業フォルダ）で開始した場合は、すでに作業ブランチが作成されているため新たに切らない。** 代わりに `git branch -m feature/xxx` でブランチ名を [CONTRIBUTING.md](CONTRIBUTING.md) の命名規則に合わせてから作業する。

**既存コミットを書き換えない。** 最初のコミット後の追加修正は必ず新しい `git commit` で積む（`git commit --amend` / `rebase` で履歴を書き換えない。例外は直前の未pushコミットの**メッセージのみ**修正）。
**`main` へ直接 push しない。** push は作業ブランチへ、`main` への反映はPRマージのみ。

## 設計ドキュメント

[doc/index.md](doc/index.md) を起点とする。[Open Knowledge Format](https://cloud.google.com/blog/ja/products/data-analytics/how-the-open-knowledge-format-can-improve-data-sharing/) を参考に、YAMLフロントマター付きMarkdownファイルの集合として構成する（1ファイル1トピック、相互リンクで関連付け）。

| ディレクトリ | 内容 |
|-------------|------|
| [doc/requirements/](doc/requirements/index.md) | 機能要件・非機能要件 |
| [doc/tables/](doc/tables/index.md) | テーブル定義・DDL・ER図 |
| [doc/screens/](doc/screens/index.md) | 画面レイアウト・画面遷移・共通ルール |

**タスク完了時に必ず更新**: `doc/requirements/`（仕様変更時）、`doc/screens/`（画面変更時）、`doc/tables/`（テーブル変更時）。新しいテーブル・画面・要件項目を追加する場合は、既存ファイルに倣いYAMLフロントマター（`type` / `title` / `description` / `tags`、必要に応じ実装ファイルへの`resource`）を付与し、関連ファイルへの相互リンクを追加すること。

**画面イメージを描かない**: 画面イメージ（アスキーアート等の図）は設計書に描かない。配置の意図・表示条件・操作したときの動き・その形にした理由など、コードから読み取りにくいことを文章・箇条書き・表で書く。実装前に画面の形をすり合わせるための図は Issue に描き、設計書には残さない。
