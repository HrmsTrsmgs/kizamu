# Codexのモデル方針

Lunaの進行役は独立したGreenチェックを兼ねない。指定を満たせなければ未実施と理由を報告し、依存工程を保留する。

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
| テストのリファクタリング判定、Green後のリファクタリング判定・単独Refactorの判定 | TDD進行役と同じモデルID。TDD進行役の推論レベルが `medium` 以下なら `high`、`high` 以上ならTDD進行役と同じレベル |

解除に仕様の再検討やテスト修正が要る場合は記述担当に戻す。Greenチェックは、差分と実測を照合しても技術判断が割れる箇所だけSolに渡す。未決の仕様や承認は会話担当に戻す。

委任ツールがモデルIDと推論レベルの指定を受け付けることを確認する。TDD進行役と同じ設定を使う場合も、親の会話履歴を引き継がずにその設定を指定または継承できることを確認する。

[Codexのサブエージェント公式ガイド](https://learn.chatgpt.com/docs/agent-configuration/subagents)
