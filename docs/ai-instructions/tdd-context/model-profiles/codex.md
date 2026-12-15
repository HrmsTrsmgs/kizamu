# Codexのモデル方針

共通TDDの参照版。正本は `codex-workflows/skills/tdd-workflow/references/model-profiles/codex.md`。

委任できる場合の割り当ては次のとおり。

| 担当 | モデル・推論レベル |
| --- | --- |
| テスト記述・Skip解除・Skip登録、テストのリファクタリング、Red | TDD進行役と同じモデルID・推論レベル |
| Green | `gpt-6-luna`・`medium` |
| Greenチェック | `gpt-6.1-terra`・`high` |
| Refactor | TDD進行役と同じモデルID・推論レベル |
| テストのリファクタリング判定、Green後のリファクタリング判定・単独Refactorの判定 | TDD進行役と同じモデルID。TDD進行役の推論レベルが `medium` 以下なら `high`、`high` 以上ならTDD進行役と同じレベル |

委任ツールがモデルIDと推論レベルの指定を受け付けることを確認する。TDD進行役と同じ設定を使う場合も、親の会話履歴を引き継がずにその設定を指定または継承できることを確認する。

[Codexのサブエージェント公式ガイド](https://learn.chatgpt.com/docs/agent-configuration/subagents)
