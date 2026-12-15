# TDDの入口

[共通版の選び方](../../AGENTS.ja.md#今回の共通版) で対応版を確認できたら、共通Skill `tdd-workflow` を使う。それ以外は [同梱の進行手順](tdd-context/run.ja.md) を使う。固有の制約と記録先は [AGENTS.md](../../AGENTS.ja.md) に従う。

進行役は選んだ進行手順とモデル方針、委任された工程担当は同じ側の [工程共通](tdd-context/common.ja.md) と担当工程だけを読む。共通Skillと参照版を混用しない。レビュー・コミット・段階停止の詳細は進行手順に集約する。

- [テスト記述・Skip解除](tdd-context/test-writing.ja.md)
- [Red](tdd-context/red.ja.md)
- [Green](tdd-context/green.ja.md)
- [Refactor](tdd-context/refactor.ja.md)
- [モデル方針（工程開始前に確認）](tdd-context/models.ja.md)

## モデル割り当てと引き継ぎ

Codexで委任するときは、導入済みの共通Skillと同梱版のどちらでも、以下の割り当てと引き継ぎを優先する。

| 担当 | モデルと推論レベル |
| --- | --- |
| テスト記述・Skip解除・Skip登録 | TDD進行役と同じモデルID。推論レベルはTDD進行役が `medium` 以下なら `high`、`high` 以上ならTDD進行役と同じレベル |
| Red | Luna系を `medium` で起動できる場合はその構成を使う。指定できなければTDD進行役と同じモデルID・推論レベル |
| Greenチェック | TDD進行役と同じモデルIDで `medium` |

テスト記述担当には、今回の振る舞いと確定契約に加え、把握している関連テストの場所・識別子・検証する契約、対応するSkip、関連するArrange・テストデータの参照先を渡す。担当は同じ契約の既存テストを活用し、同じ前提の準備を再利用して、今回の一件を用意する。

リファクタリングの判定担当には、基準版・開始時の既存差分・対象版、判定範囲、維持する契約と関連テストを渡す。再判定は同じ担当に最新版を渡し、担当が自身の前回の指摘を最新版に照らして確認する。
