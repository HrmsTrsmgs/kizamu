# Codexのモデル方針

共通TDDの参照版。正本は `codex-workflows/skills/tdd-workflow/references/model-profiles/codex.md`。

委任できる場合の割り当ては次のとおり。

| 担当 | モデル・推論レベル |
| --- | --- |
| テスト全体設計・記述、Skip登録・内容の見直し | `gpt-6.2-sol`・`high` |
| 既存Skipの解除だけ | `gpt-6.1-terra`・`medium` |
| テストのリファクタリング、Red | TDD進行役と同じモデルID・推論レベル |
| Green | `gpt-6-luna`・`medium` |
| Greenチェック | `gpt-6.1-terra`・`medium` |
| Greenチェックで判断が難しい箇所の再検討 | `gpt-6.2-sol`・`medium` |
| Refactor | TDD進行役と同じモデルID・推論レベル |
| テスト・Green後・単独Refactorの判定と再判定 | 最低 `gpt-6.2-sol`。TDD進行役が対応する上位モデル（例 `gpt-6.2-astra`）を使用していれば同じモデルID。推論レベルは最低 `high` とし、TDD進行役の設定がそれより高ければ引き継ぐ。 |

解除に仕様の再検討やテスト修正が要る場合は記述担当に戻す。Greenチェックは、差分と実測を照合しても技術判断が割れる箇所だけSolに渡す。未決の仕様や承認は会話担当に戻す。

指定した上位モデルで判定担当を起動できなければ、理由を報告し、`gpt-6.2-sol` で必要な推論レベルを使えるか確認する。判定については[共通の代行手順](../models.md)にも上表の下限を適用する。基準を満たす担当がいなければ、判定は未実施と報告し、その判定を必要とする次の工程は保留する。

進行役のLunaは独立したGreenチェックを兼ねない。Greenチェック担当を指定どおり起動できなければ、未実施と理由を報告し、依存する工程を保留する。

委任ツールがモデルIDと推論レベルの指定を受け付けることを確認する。TDD進行役と同じ設定を使う場合も、親の会話履歴を引き継がずにその設定を指定または継承できることを確認する。

[Codexのサブエージェント公式ガイド](https://learn.chatgpt.com/docs/agent-configuration/subagents)
