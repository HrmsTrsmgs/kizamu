# Codexのモデル方針

[モデル方針](../models.ja.md)に従い、進行役は対象工程の行からモデルと推論を一組で選ぶ。ユーザー・プロジェクトの明示指定を優先する。進行役の切り替えだけでは下表は変わらない。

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

同じ設定でも[工程の分離](../run.ja.md)を守る。起動権限を確認し、各工程の開始時に表の指定と実設定を照合する。

代行時も整理の判定・再判定はTerra・`high`以上とする。進行役のLunaが独立したGreenチェックを兼ねない。指定を満たせなければ未実施と理由を報告し、依存する工程を保留する。その他の起動失敗は[共通の代行手順](../models.ja.md)に従う。

[Codexのサブエージェント公式ガイド](https://learn.chatgpt.com/docs/agent-configuration/subagents)
