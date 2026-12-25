# AIの作業記録

Kizamuの開発に使う調査資料や計画を探すためのページです。アプリの機能や試し方を知りたい場合は、[KizamuのREADME](../README.md)を参照してください。

## 現在の記録先

再開時はGitHub Projectの対象作業と現在のGit状態を確認します。このディレクトリには、後から参照する調査・計画と、他では追えない引継ぎだけを残します。確定仕様・判断は下記の正本を参照し、内容はここへ複製しません。

| 記録 | 用途 |
| --- | --- |
| [GitHub Project #1](https://github.com/users/HrmsTrsmgs/projects/1) | 公開ベータとMVPの条件、作業単位、着手前の確認事項、進捗 |
| [可読性リファクタリング実行計画](readability-refactoring-plan.md) | 製品コードと全テストの全行精査、修正の判断基準と完了条件 |
| [基準版 49bce6e のリファクタリングレビュー](refactoring-review-49bce6e.md) | 製品・テスト・スクリプト・設定の修正箇所、手順と維持する仕様 |
| [ViewとViewModelの部品化の判断](view-viewmodel-componentization-plan.md) | タイマー共用を見送った理由と現行設計の参照先 |
| [WinUI 3版と変更通知の設計](../docs/winui3-design.md) | .NET Domain・ViewModelの共用とクライアント間同期の設計検討 |
| [判断記録](../docs/decisions.md) | 確定した判断と理由 |
| [初期コンセプト](../docs/concept.md) | 初期構想と根拠を確認できた方針の区別 |
| [開発候補](development-candidates.md) | 未確定事項・検討候補 |

## 整理の手順

追加・更新・再開・中断時は[AGENTS.mdの「仕様・判断と記録先」](../AGENTS.md#仕様判断と記録先)に従います。移設した場合はこの一覧と参照元を更新します。

利用・開発文書や長く残す設計判断は `docs/` 等の既存資料、指示は `docs/ai-instructions/` に置きます。一時実験・生成物・生ログは既存の無視対象へ置き、この場所に秘密情報や端末固有の絶対パスを残しません。
