# Codexのモデル方針

共通TDDの参照版。正本は `codex-workflows/skills/tdd-workflow/references/model-profiles/codex.md`。

委任できる場合の割り当ては次のとおり。

| 担当 | モデル・推論レベル |
| --- | --- |
| テスト記述・Skip解除・Skip登録、テストのリファクタリング、Red | TDD進行役と同じモデルID・推論レベル |
| Green | `gpt-6-luna`・`medium` |
| Greenチェック | `gpt-6.1-terra`・`high` |
| Refactor | TDD進行役と同じモデルID・推論レベル |
| テスト・Green後・単独Refactorの判定と再判定 | 最低 `gpt-6.2-sol`。TDD進行役が対応する上位モデル（例 `gpt-6.2-astra`）を使用していれば同じモデルID。推論レベルは最低 `high` とし、TDD進行役の設定がそれより高ければ引き継ぐ。 |

指定した上位モデルで判定担当を起動できなければ、理由を報告し、`gpt-6.2-sol` で必要な推論レベルを使えるか確認する。判定については[共通の代行手順](../models.md)にも上表の下限を適用する。基準を満たす担当がいなければ、判定は未実施と報告し、その判定を必要とする次の工程は保留する。

委任ツールがモデルIDと推論レベルの指定を受け付けることを確認する。TDD進行役と同じ設定を使う場合も、親の会話履歴を引き継がずにその設定を指定または継承できることを確認する。

[Codexのサブエージェント公式ガイド](https://learn.chatgpt.com/docs/agent-configuration/subagents)
