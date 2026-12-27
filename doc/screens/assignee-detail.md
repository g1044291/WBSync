---
type: Screen
title: 担当者詳細
description: 担当者名・生産性係数・個人休日を設定し、グローバル担当者との連携を解除できる画面。
tags: [ui, assignee, holiday]
resource: ../../src/WBSync/Components/Pages/AssigneeDetail.razor
---

# 担当者詳細

## 要素

| 要素 | 説明 |
|------|------|
| 戻るボタン | [担当者一覧](assignee-list.md) へ戻る |
| グローバル担当者との連携 | 連携している場合のみ、画面上部に連携先の担当者名と「連携解除」ボタンを表示。確認後に連携を解除し、プロジェクト専用の担当者にする |
| 担当者名 | テキスト入力で編集可能。保存ボタンで確定。グローバル担当者と連携中は編集できない |
| 生産性係数 | 数値入力。保存ボタンで確定。0 以下はエラー表示。[タスク編集モーダル](task-edit-modal.md)での予定工数の自動計算に使う |
| 個人休日リスト | 登録済みの休日を日付・メモ付きで一覧表示 |
| 追加ボタン | 日付ピッカーとメモ入力で休日を追加 |
| 削除ボタン | 対象の休日を削除 |

> 担当者がグローバル担当者と連携している場合、稼働日判定ではこの画面の個人休日に加えて、[グローバル担当者詳細](global-assignee-detail.md) で登録した休日も合算される（この画面の一覧にはプロジェクト側で登録した休日のみ表示する）。

## 関連

* 要件: [../requirements/assignee-management.md](../requirements/assignee-management.md), [../requirements/holiday-settings.md](../requirements/holiday-settings.md)
* テーブル: [assignees](../tables/assignees.md), [assignee_holidays](../tables/assignee_holidays.md)
* 連携先: [グローバル担当者詳細](global-assignee-detail.md)
