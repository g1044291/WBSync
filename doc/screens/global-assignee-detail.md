---
type: Screen
title: グローバル担当者詳細モーダル
description: グローバル担当者マスタの担当者名・生産性係数・個人休日を設定するモーダル。休日は連携しているプロジェクト内担当者に合算される。
tags: [ui, assignee, holiday]
resource: ../../src/WBSync/Components/Modals/GlobalAssigneeDetailModal.razor
---

# グローバル担当者詳細モーダル

[担当者設定モーダル](global-assignee-settings-modal.md)の各行の「詳細」ボタンから開く。画面は遷移しないため、呼び出し元の[プロジェクト一覧](project-list.md)・[横断ビュー](cross-project-view.md)・[横断稼働時間カレンダー](cross-project-workload-calendar.md)の表示状態は変わらない。モーダルを重ねないように、開いている間は担当者設定モーダルの一覧を隠し、閉じると変更後の内容で一覧を表示し直す。

## 要素

| 要素 | 説明 |
|------|------|
| 閉じるボタン / 背景クリック | [担当者設定モーダル](global-assignee-settings-modal.md)の一覧に戻る。保存していない入力は破棄する |
| 担当者名 | テキスト入力で編集可能。保存ボタンで確定。空欄・既存名との重複はエラー表示 |
| 生産性係数 | 数値入力で編集可能。保存ボタンで確定。0 以下はエラー表示。プロジェクト側の担当者作成時にコピーされる初期値であり、保存しても既存のプロジェクト内担当者の係数は変わらない。初期値として使うことを入力欄の下に注記する |
| 個人休日リスト | 登録済みの休日を日付順・メモ付きで一覧表示。連携しているすべてのプロジェクトの担当者に反映されることを一覧の上に注記する |
| 追加ボタン | 個人休日リストの上に追加フォーム（日付ピッカー・メモ・取消・保存）を表示する。日付は必須で、同一日付の重複はエラー表示 |
| 削除ボタン | 対象の休日を削除 |

## 休日の反映

ここで登録した休日は、`global_assignee_id` でこのグローバル担当者と連携しているすべてのプロジェクト内担当者の個人休日として、稼働日判定時に合算（和集合）される。コピーではないため、追加・削除はスケジュール再計算・ガントチャート・工数管理・ダッシュボードの次回読み込み時から反映される。横断ビューから開いた場合は、担当者設定モーダルを閉じたときに表示中のプロジェクトへ反映する。詳細は [../requirements/holiday-settings.md](../requirements/holiday-settings.md) を参照。

## 関連

* 要件: [../requirements/assignee-management.md](../requirements/assignee-management.md), [../requirements/holiday-settings.md](../requirements/holiday-settings.md)
* テーブル: [global_assignees](../tables/global_assignees.md), [global_assignee_holidays](../tables/global_assignee_holidays.md)
* 類似画面: [担当者詳細モーダル](assignee-detail.md)（プロジェクト内担当者）
