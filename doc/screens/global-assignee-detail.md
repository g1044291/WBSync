---
type: Screen
title: グローバル担当者詳細
description: グローバル担当者マスタの担当者名・生産性係数・個人休日を設定する画面。休日は連携しているプロジェクト内担当者に合算される。
tags: [ui, assignee, holiday]
resource: ../../src/WBSync/Components/Pages/GlobalAssigneeDetail.razor
---

# グローバル担当者詳細

ルート: `/global-assignees/{GlobalAssigneeId}`

## レイアウト

```
┌────────────────────────────────────────┐
│ [←戻る]  グローバル担当者詳細           │
├────────────────────────────────────────┤
│ 担当者名    [山田 太郎___________] [保存] │
├────────────────────────────────────────┤
│ 生産性係数  [1.0_________________] [保存] │
│ プロジェクトに担当者を追加するときの初期値… │
├────────────────────────────────────────┤
│ 個人休日                        [+ 追加] │
│ ここで設定した休日は、連携している…      │
│ ┌──────────────────────────────────┐  │
│ │ 2025/06/10  有給休暇      [削除]  │  │
│ │ 2025/07/15  夏季休暇      [削除]  │  │
│ └──────────────────────────────────┘  │
└────────────────────────────────────────┘
```

## 要素

| 要素 | 説明 |
|------|------|
| 戻るボタン | 遷移元の画面（[プロジェクト一覧](project-list.md) または [横断ビュー](cross-project-view.md)）へ戻り、[担当者設定モーダル](global-assignee-settings-modal.md)を開いた状態で表示する |
| 担当者名 | テキスト入力で編集可能。保存ボタンで確定。空欄・既存名との重複はエラー表示 |
| 生産性係数 | 数値入力で編集可能。保存ボタンで確定。0 以下はエラー表示。プロジェクト側の担当者作成時にコピーされる初期値であり、保存しても既存のプロジェクト内担当者の係数は変わらない |
| 個人休日リスト | 登録済みの休日を日付順・メモ付きで一覧表示 |
| 追加ボタン | 日付ピッカーとメモ入力のモーダルで休日を追加。同一日付の重複はエラー表示 |
| 削除ボタン | 対象の休日を削除 |

## 休日の反映

ここで登録した休日は、`global_assignee_id` でこのグローバル担当者と連携しているすべてのプロジェクト内担当者の個人休日として、稼働日判定時に合算（和集合）される。コピーではないため、追加・削除はスケジュール再計算・ガントチャート・工数管理・ダッシュボードの次回読み込み時から反映される。詳細は [../requirements/holiday-settings.md](../requirements/holiday-settings.md) を参照。

## 遷移元

* [プロジェクト一覧](project-list.md) または [横断ビュー](cross-project-view.md) の[担当者設定モーダル](global-assignee-settings-modal.md) → 各行の「詳細」ボタン

## 関連

* 要件: [../requirements/assignee-management.md](../requirements/assignee-management.md), [../requirements/holiday-settings.md](../requirements/holiday-settings.md)
* テーブル: [global_assignees](../tables/global_assignees.md), [global_assignee_holidays](../tables/global_assignee_holidays.md)
* 類似画面: [担当者詳細](assignee-detail.md)（プロジェクト内担当者）
