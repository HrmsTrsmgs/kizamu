# Codexのモデル方針

Lunaの進行役は独立したGreenチェックを兼ねない。指定を満たせなければ未実施と理由を報告し、依存工程を保留する。

共通TDDの参照版。正本は `codex-workflows/skills/tdd-workflow/references/model-profiles/codex.md`。

[進行役の起動と切り替え](../models.md)に従い、TDD進行役が各工程の開始時に次の設定を確認する。ユーザー・プロジェクトの明示指定を優先する。進行役だけを切り替えた場合も表の固定指定は維持する。

| 担当 | モデルID | 推論レベル |
| --- | --- | --- |
| テスト全体設計・記述、Skip登録・内容の見直し | `gpt-6.2-sol` | `high` |
| 既存Skipの解除だけ | `gpt-6.1-terra` | `medium` |
| Red、Green | `gpt-6-luna` | `medium` |
| Greenチェック | `gpt-6.1-terra` | `medium` |
| Greenチェックで判断が難しい箇所の再検討 | `gpt-6.2-sol` | `medium` |
| テスト・Green後・単独Refactorの判定と再判定 | `gpt-6.1-terra` | `high` |
| テスト・Green後・単独Refactorの実施 | `gpt-6.1-terra` | `medium` |

解除に仕様の再検討やテスト修正が要る場合は記述担当に戻す。Greenチェックは、差分と実測を照合しても技術判断が割れる箇所だけSolに渡す。未決の仕様や承認は会話担当に戻す。

同じ設定でも[工程の分離](../run.md)を守る。委任ツールで親履歴を渡さずにモデルと推論レベルを指定できること、起動時に実際の設定が一致することを確かめる。判定・再判定は代行時もTerra・`high`以上を必要とする。満たせなければ未実施と理由を報告し、依存する工程を保留する。その他の起動失敗は[共通の代行手順](../models.md)に従う。

[Codexのサブエージェント公式ガイド](https://learn.chatgpt.com/docs/agent-configuration/subagents)
