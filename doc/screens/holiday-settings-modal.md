---
type: Screen
title: 休日設定モーダル
description: アプリ全体の休日（祝日等）を登録・管理するモーダル。プロジェクト一覧・横断ビュー・横断稼働時間カレンダーからモーダルで開く。
tags: [ui, holiday]
resource: ../../src/WBSync/Components/Modals/HolidaySettingsModal.razor
---

# 休日設定モーダル

[プロジェクト一覧](project-list.md) のフッター、または[横断ビュー](cross-project-view.md)・[横断稼働時間カレンダー](cross-project-workload-calendar.md) の左メニューの「休日設定」からモーダルとして開く。ページ遷移は発生しない。

## 要素

| 要素 | 説明 |
|------|------|
| 閉じるボタン / 背景クリック | モーダルを閉じて元の画面に戻る |
| 固定休日の注記 | 土日は自動的に休日であることを表示 |
| 休日リスト | 登録済みの休日を日付・名称付きで一覧表示 |
| CSVインポートボタン | ファイル選択ダイアログを開き、選択したCSVファイル（1列目に `yyyy/MM/dd` または `yyyy-MM-dd` 形式の日付）から休日を一括登録。既存データおよびCSV内の重複日付はスキップし、結果（登録件数・スキップ件数）をメッセージ表示 |
| 追加ボタン | 休日リストの上にインラインフォーム（日付ピッカー・休日名・取消・保存）を展開。日付は必須で、登録済みの日付を保存しようとした場合は登録せずエラー表示（フォームは開いたまま） |
| 削除ボタン | 対象の休日を削除 |

## 関連

* 要件: [../requirements/holiday-settings.md](../requirements/holiday-settings.md)
* テーブル: [global_holidays](../tables/global_holidays.md)
