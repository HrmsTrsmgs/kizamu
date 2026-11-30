# AIの作業記録

Kizamuの開発に使う調査資料や計画を探すためのページです。アプリの機能や試し方を知りたい場合は、[KizamuのREADME](../README.md)を参照してください。

## 現在の記録先

開発を再開するときは、MVP実装計画の「現在の次作業」から確認できます。調査の背景、採用した設計、そのほかの候補は、目的に合う資料を下の一覧から選んでください。

| 記録 | 用途 |
| --- | --- |
| [MVP実装計画](mvp-implementation-plan.md) | 作業単位、着手前の質問、「現在の次作業」の引継ぎ |
| [可読性リファクタリング実行計画](readability-refactoring-plan.md) | 製品コードと全テストの全行精査、修正の判断基準と完了条件 |
| [ViewとViewModelの部品化 作業一覧](view-viewmodel-componentization-plan.md) | Blazor・Reactの部品化、状態不整合の修正と検証 |
| [フレームワーク推奨・責務・可読性の全行レビュー](framework-refactoring-review.md) | f75b434 を精査した修正候補、判断事項、項目別の検証方法 |
| [判断記録](../docs/decisions.md) | 確定した判断と理由 |
| [開発候補](development-candidates.md) | 未確定事項・検討候補 |
| [ロードマップ](../docs/roadmap.md) | 製品の開発方針 |

## 整理の手順

追加・更新・再開・中断時は[AGENTS.mdの「仕様・判断と記録先」](../AGENTS.md#仕様判断と記録先)に従います。移設した場合はこの一覧と参照元を更新します。

利用・開発文書や長く残す設計判断は `docs/` 等の既存資料、指示は `docs/ai-instructions/` に置きます。一時実験・生成物・生ログは既存の無視対象へ置き、この場所に秘密情報や端末固有の絶対パスを残しません。
