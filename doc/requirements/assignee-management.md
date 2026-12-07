---
type: Requirement
title: 担当者管理
description: 担当者の登録・管理に関する機能要件。
tags: [requirements, assignee]
---

# 担当者管理

* 担当者はプロジェクト内で登録・管理する（アプリ全体での共有なし）
* 担当者の休日（有給・不在日など）はプロジェクト内で手動登録する
* グローバル担当者マスタにも個人休日を登録できる（[グローバル担当者詳細](../screens/global-assignee-detail.md)）
* プロジェクト内担当者がグローバル担当者と連携している場合、稼働日判定ではプロジェクト側の個人休日とグローバル担当者の個人休日を **合算（和集合）** する
  * コピーではなくライブ連携のため、グローバル担当者に後から追加した休日も、連携済みのすべてのプロジェクト担当者に即時反映される
  * 連携を解除した担当者（プロジェクト専用担当者）には合算されない
* 生産性係数は担当者作成時にグローバルマスタの値をコピーし、以後はプロジェクト側で独立して編集する（休日とは扱いが異なる）

## 関連

* テーブル: [assignees](../tables/assignees.md), [assignee_holidays](../tables/assignee_holidays.md), [global_assignees](../tables/global_assignees.md), [global_assignee_holidays](../tables/global_assignee_holidays.md)
* 画面: [担当者一覧](../screens/assignee-list.md), [担当者詳細](../screens/assignee-detail.md), [グローバル担当者詳細](../screens/global-assignee-detail.md)
