@AGENTS.md

## Claude Codeでの対応

`AGENTS.md` と参照先にあるCodex固有の操作は、Claude Codeでは次のものに置き換える。工程分離、作業場所、記録先、レビューとコミットの規則はそのまま適用する。

| Codexでの操作 | Claude Codeでの対応 |
| --- | --- |
| 新しいCodexチャット | 新しいセッション。デスクトップアプリでは、統括のセッションからセッション開始機能で、作業フォルダー・モデル・effortを指定して起動できる。CLIではユーザーが対象の作業ツリーで `claude` を起動する |
| 新しいチャットのモデル `gpt-6.1-terra`・推論 `medium` | `claude-sonnet-5-5`・effort `medium`。利用できなければ黙って代替せず報告する。既存セッションのモデルは変更しない |
| `$start-codex-worktree-chat` | 既存の作業ツリーを優先する。追加する場合はCodexと同じ作業ツリールートの下に `<作業名>/<リポジトリ名>/` の順で `git worktree add` を使って作り、そのフォルダーを指定してセッションを開始する。 |
| チャットID | セッションID |
| サブエージェントのモデル・推論レベルの指定 | [Claude Codeの割り当て](docs/ai-instructions/tdd.md#claude-codeの割り当て) |
| `wait_agent` による待機 | [Claude Codeでの待機](docs/ai-instructions/tdd.md#claude-codeでの待機) |
| 委任した担当への質問・追加指示・再利用 | SendMessageで同じ担当に送る |

* セッション開始機能では、統括より上位のモデルや高いeffortを指定できない。必要な設定で起動できない場合は、ユーザーに新しいセッションの作成を依頼する。
* 個人共通の指示や共通Skillを現在のセッションで使えない場合は、[リポジトリ内の共通指示](docs/ai-instructions/common-guidance.md) と `AGENTS.md` が案内する作業別の参照文書を使う。
* Codespaceの停止でオフラインになったClaude Codeの会話は、手元のPCで `./scripts/ai/Restore-CodespaceClaude.ps1` を実行してつなぎ直す。ユーザーにCodespace内での操作を頼まない。引数と前提はスクリプトのヘルプに従う。
