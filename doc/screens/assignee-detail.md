---
type: Screen
title: 担当者詳細モーダル
description: 担当者名・生産性係数・個人休日を設定し、グローバル担当者との連携を解除できるモーダル。
tags: [ui, assignee, holiday]
resource: ../../src/WBSync/Components/Modals/AssigneeDetailModal.razor
---

# 担当者詳細モーダル

[プロジェクトの担当者設定モーダル](assignee-list.md)の各行の「詳細」ボタンから開く。モーダルを重ねないように、開いている間は担当者設定モーダルの一覧を隠す。

## 要素

| 要素 | 説明 |
|------|------|
| 閉じるボタン / 背景クリック | [プロジェクトの担当者設定モーダル](assignee-list.md)の一覧に戻る。保存していない入力は破棄する |
| グローバル担当者との連携 | 連携している場合のみ、モーダルの上部に連携先の担当者名と「連携解除」ボタンを表示。確認後に連携を解除し、プロジェクト専用の担当者にする |
| 担当者名 | テキスト入力で編集可能。保存ボタンで確定。空欄はエラー表示。グローバル担当者と連携中は編集できない |
| 生産性係数 | 数値入力。保存ボタンで確定。0 以下はエラー表示。[タスク編集モーダル](task-edit-modal.md)での予定工数の自動計算に使う |
| 個人休日リスト | 登録済みの休日を日付・メモ付きで一覧表示 |
| 追加ボタン | 個人休日リストの上に追加フォーム（日付ピッカー・メモ・取消・保存）を表示する。日付は必須で、同一日付の重複はエラー表示 |
| 削除ボタン | 対象の休日を削除 |

> 担当者がグローバル担当者と連携している場合、稼働日判定ではこのモーダルの個人休日に加えて、[グローバル担当者詳細モーダル](global-assignee-detail.md) で登録した休日も合算される（このモーダルの一覧にはプロジェクト側で登録した休日のみ表示する）。

## 関連

* 要件: [../requirements/assignee-management.md](../requirements/assignee-management.md), [../requirements/holiday-settings.md](../requirements/holiday-settings.md)
* テーブル: [assignees](../tables/assignees.md), [assignee_holidays](../tables/assignee_holidays.md)
* 連携先: [グローバル担当者詳細モーダル](global-assignee-detail.md)
