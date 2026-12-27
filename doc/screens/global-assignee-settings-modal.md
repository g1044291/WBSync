---
type: Screen
title: 担当者設定モーダル
description: アプリ全体で共有するグローバル担当者マスタの一覧・追加・編集・削除を行うモーダル。プロジェクト一覧・横断ビュー・横断稼働時間カレンダーから開く。
tags: [ui, assignee]
resource: ../../src/WBSync/Components/Modals/GlobalAssigneeSettingsModal.razor
---

# 担当者設定モーダル

[プロジェクト一覧](project-list.md) のフッター、または[横断ビュー](cross-project-view.md)・[横断稼働時間カレンダー](cross-project-workload-calendar.md) の左メニューの「担当者設定」から開く。プロジェクト内の担当者を管理する[プロジェクトの担当者設定モーダル](assignee-list.md)とは別のモーダル。

## 要素

| 要素 | 説明 |
|------|------|
| 担当者リスト | グローバル担当者の名前と生産性係数（`×1.5` の形式）を一覧表示。0件の場合は「担当者が登録されていません」と表示 |
| 追加ボタン | 一覧の上に追加フォーム（担当者名・生産性係数・取消・保存）を表示 |
| 詳細ボタン | 一覧に代えて[グローバル担当者詳細モーダル](global-assignee-detail.md)を表示する（個人休日の設定はこちらで行う）。詳細を閉じると、変更後の内容で一覧に戻る。入力中の追加・編集フォームは破棄する |
| 編集ボタン | その行を編集フォーム（担当者名・生産性係数・取消・保存）に切り替える |
| 削除ボタン | 確認ダイアログを出さずに削除する。連携していたプロジェクト内担当者は残り、連携だけが解除される |

* 入力チェック：担当者名は必須で、既存の名前との重複は不可。生産性係数は 0 より大きい値
* 追加フォームと編集フォームは同時に開かない

## 関連

* 要件: [../requirements/assignee-management.md](../requirements/assignee-management.md)
* テーブル: [global_assignees](../tables/global_assignees.md), [assignees](../tables/assignees.md)
* 詳細: [グローバル担当者詳細モーダル](global-assignee-detail.md)
