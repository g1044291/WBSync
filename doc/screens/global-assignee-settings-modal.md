---
type: Screen
title: 担当者設定モーダル
description: アプリ全体で共有するグローバル担当者マスタの一覧・追加・編集・削除を行うモーダル。プロジェクト一覧・横断ビューから開く。
tags: [ui, assignee]
resource: ../../src/WBSync/Components/Modals/GlobalAssigneeSettingsModal.razor
---

# 担当者設定モーダル

[プロジェクト一覧](project-list.md) の☰メニュー、または[横断ビュー](cross-project-view.md) の左メニューの「担当者設定」から開く。プロジェクト内の担当者を管理する[担当者一覧](assignee-list.md)とは別の画面。

## 要素

| 要素 | 説明 |
|------|------|
| 担当者リスト | グローバル担当者の名前と生産性係数（`×1.5` の形式）を一覧表示。0件の場合は「担当者が登録されていません」と表示 |
| ＋ 追加ボタン | 一覧の上に追加フォーム（担当者名・生産性係数・取消・保存）を表示 |
| 詳細ボタン | [グローバル担当者詳細](global-assignee-detail.md) へ遷移（個人休日の設定はこちらで行う） |
| 編集ボタン | その行を編集フォーム（担当者名・生産性係数・取消・保存）に切り替える |
| 削除ボタン | 確認ダイアログを出さずに削除する。連携していたプロジェクト内担当者は残り、連携だけが解除される |

* 入力チェック：担当者名は必須で、既存の名前との重複は不可。生産性係数は 0 より大きい値
* 追加フォームと編集フォームは同時に開かない

## 関連

* 要件: [../requirements/assignee-management.md](../requirements/assignee-management.md)
* テーブル: [global_assignees](../tables/global_assignees.md), [assignees](../tables/assignees.md)
* 遷移先: [グローバル担当者詳細](global-assignee-detail.md)
