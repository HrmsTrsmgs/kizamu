# Claude Codeのモデル方針

共通TDDの参照版。正本は `codex-workflows/skills/tdd-workflow/references/model-profiles/claude-code.md`。

この表はClaude CodeでTDDを進行するときの既定値。TDD進行役は、ユーザーやプロジェクトによる指定がなければSonnetの最新版の `medium` で開始する。すでに動いているTDD進行役では現在の有効な設定を基準にする。

モデルは系列名（`sonnet`・`haiku` など、Claude Codeの別名）で指定し、起動時点の最新版を使う。バージョン番号は書かない。

| 担当 | モデル | effort |
| --- | --- | --- |
| TDD進行役の既定値 | `sonnet` | `medium` |
| テスト記述・Skip解除・Skip登録、Red、リファクタリングの実施（テスト・Green後・単独） | TDD進行役と同じモデル | TDD進行役と同じ値 |
| Green | `haiku` | `medium` |
| Greenの過剰実装チェック | `sonnet` | `high` |
| テストのリファクタリング判定、Green後のリファクタリング判定・単独Refactorの判定 | TDD進行役と同じモデル | TDD進行役が `low` または `medium` なら `high`。TDD進行役が `high`、`xhigh`、`max` なら同じ値 |

## 適用時の確認

履歴を引き継がない通常のサブエージェントを使う。TDD進行役と同一のモデルは、カスタムサブエージェント定義の `model: inherit` で指定できる。系列を固定する工程は、定義の `model` に表の名前を指定する。`effort` はエージェント定義または対応するバージョンでの起動時指定で適用する。実際に使われたモデルが表と同じ系列かを確認し、系列が違えば報告する。同じ系列での版の違いは不一致として扱わない。

TDD進行役が `auto` などで有効な effort を確認できない場合や、環境変数・管理設定・利用権限により表の組み合わせで起動できない場合は、該当工程と理由を報告し、[共通モデル方針のTDD進行役による代行](../models.md)に従う。

[Claude Codeのモデル・effort設定](https://code.claude.com/docs/en/model-config#adjust-effort-level) · [サブエージェントの設定](https://code.claude.com/docs/en/sub-agents)
