# Claude Codeのモデル方針

共通TDDの参照版。正本は `codex-workflows/skills/tdd-workflow/references/model-profiles/claude-code.ja.md`。

Claude CodeでTDDを進めるときの既定値。統括は、ユーザーやプロジェクトによる指定がなければ Claude Sonnet 5.5 の `medium` で開始する。すでに動いている統括では現在の有効な設定を基準にする。

| 担当 | モデル | effort |
| --- | --- | --- |
| 統括の既定値 | `claude-sonnet-5-5` | `medium` |
| テスト記述・Skip解除・Skip登録、Red、リファクタリングの実施（テスト・Green後・単独） | 統括と同じモデル | 統括と同じ値 |
| Green | `claude-haiku-5-5` | `medium` |
| Greenの過剰実装チェック | `claude-sonnet-5-5` | `high` |
| テストのリファクタリング判定、Green後のリファクタリング判定・単独Refactorの判定 | 統括と同じモデル | 統括が `low` または `medium` なら `high`。統括が `high`、`xhigh`、`max` なら同じ値 |

## 適用時の確認

履歴を引き継がない通常のサブエージェントを使う。統括と同一のモデルは、カスタムサブエージェント定義の `model: inherit` で指定できる。固定モデルの工程は、定義の `model` に表のモデルIDを指定する。`effort` はエージェント定義または対応するバージョンでの起動時指定で適用する。起動時にモデルの別名を使う場合は、表のモデルIDに解決されることを確認する。

統括が `auto` などで有効な effort を確認できない場合や、環境変数・管理設定・利用権限により表の組み合わせで起動できない場合は、該当工程と理由を報告し、[共通モデル方針の統括による代行](../models.ja.md)に従う。

[Claude Codeのモデル・effort設定](https://code.claude.com/docs/en/model-config#adjust-effort-level) · [サブエージェントの設定](https://code.claude.com/docs/en/sub-agents)
