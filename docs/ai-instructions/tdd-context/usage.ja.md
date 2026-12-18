# RGRのトークン使用量

## 共通規約の更新（2026-12-19.4 / TDD 2026-12-19.2）

同じ事項について、この節を以下の旧版の記述に優先する。プロジェクト固有の手順・制約は維持する。

担当ごとに適用する担当表と明示指定を照合する。起動情報や同じ実行の記録から実際のモデル・推論を確認し、希望値で補わない。不一致と未確認を区別して報告する。判定の下限など必須条件が未確認なら依存工程を保留する。同じ実行の使用量を重複して記録しない。


共通TDDの参照版。正本は `codex-workflows/skills/tdd-workflow/references/usage.ja.md`。

進行役は、RGRの各工程とサブ工程の実行ごとに、ツールが返したトークン使用量を作業単位のログへ追記する。テスト記述内の判定・整理・再判定、Greenチェック、差し戻し後の再実行も別々に記録する。進行役が代行した場合も同じ方法で記録する。

## 保存先と項目

Git管理外の開発用フォルダーにある `_ai-work-files/<リポジトリ名>/<作業名>/rgr-token-usage.jsonl` を使用する。UTF-8のJSON Linesとして、工程またはサブ工程の実行が終わるたびに一行追記する。再開時は同じログを使う。作業チャットの区切りでは、ログの相対パス、そのチャットで扱ったサイクル識別子、対象の作業ツリーの相対パス・ブランチ・確認したHEADを報告する。

- `cycle`、`phase`、`subphase`、`attempt` でサイクル、親工程、サブ工程、実行回を区別する。親工程を直接実行した場合の `subphase` は `null` とする。
- `recorded_at`、`status`、`runtime`、`model`、`effort` に、記録時刻、実行結果、利用環境、実際のモデル・推論設定を記す。
- `work_chat_id` には、その工程を進行した作業チャットの識別子を記す。工程担当の記録では、担当を直接起動したTDD進行役のチャットIDまたはセッションIDを使う。チャットを移って再開した場合は、以後の行に新しい識別子を使う。取得できない場合は `null` とし、取得できなかったことを `note` に残す。
- `worktree` に、工程の対象リポジトリ、作業ツリーの基準フォルダーとそこからの相対パス、ブランチ、実行時のHEADを記す。別の作業ツリーで再開した場合は、以後の行にその作業ツリーの情報を使う。
- `source`、`run_id`、`scope` に、計測元、照合可能な担当の実行識別子、集計範囲を記す。`usage` には取得した数値だけを元の項目名で残す。入力、出力、キャッシュ、推論、総数を取得できる範囲で保存する。
- 取得できない内訳は省略する。実行に対応する値が取れない場合は `usage` を `null` にし、`note` に理由を残す。計測値がなくても工程の記録は追記する。

実行単位のレコード例。数値と識別子は例示です。

```jsonl
{"cycle":"RGR-001","phase":"テスト記述","subphase":"リファクタリング判定","attempt":2,"recorded_at":"2026-12-04T10:00:00+09:00","status":"完了","runtime":"Codex","model":"gpt-6.2-sol","effort":"high","work_chat_id":"chat-example","worktree":{"repository":"example-repo","base":"開発用フォルダー","path":"_worktrees/example-repo/example-task","branch":"example-task","head":"0123456789abcdef0123456789abcdef01234567"},"source":"turn.completed.usage","run_id":"run-002","scope":"この実行","usage":{"input_tokens":1000,"output_tokens":200}}
```

## CodexでGit状態と一緒に記録する

開発用フォルダーに `codex-workflows` がある場合、PowerShell 7で次のように実行できる。対象のGitルート、工程を進行したチャットID、担当の実行を一意に特定できるターンIDとセッションファイルを指定する。

```powershell
$state = & ./codex-workflows/scripts/ai/Write-RgrStage.ps1 -DevelopmentRoot . -Worktree $worktree `
    -Task archive -Cycle RGR-01 -Phase Green -Status 完了 -WorkChatId $chatId `
    -TurnId $turnId -SessionFile $sessionFile
$state | Select-Object Recorded, Branch, Head, Changes
```

サブ工程には `-Subphase`、再実行には新しいターンIDと `-Attempt` を指定する。完了を確認してから記録する。同じログに同じターンIDがある場合は `Recorded` が偽になり、未計測の行も書き換えない。返されたGit状態はステージ済み・作業差分・未追跡の確認に使う。ファイル内容の確認が必要なら該当差分を読む。

担当の完了した一ターンと工程が一対一で対応する場合に使う。セッションファイルが不明なら `-SessionFile` を省き、判明した `-Model` と `-Effort` を渡せる。計測できない場合は理由と `usage: null` が残る。ターンを特定できない場合、複数工程の合算、スクリプトがない環境では上記の形式で記録する。

## 取得と集計

- 実行単位に対応するツールの使用量メタデータを優先する。Codex CLIの `--json` を使う環境では `turn.completed` の `usage`、App Serverで取得可能な環境では `thread/tokenUsage/updated` が候補になる。Claude Codeで既存の `SubagentStop` メタデータを取得できる場合は、該当サブエージェントの記録を特定し、読み取れる使用量項目だけを使う。SDKを利用中なら、結果やメッセージの使用量が対象実行に対応する場合に使う。
- 同じ実行の通知が複数ある場合は、実行識別子やメッセージIDで重複を除く。累計値は同じ集計範囲の開始・終了値が揃う場合に限り差分を使う。工程別に分けられない数値は、その合算範囲を示して一度だけ記録し、各工程には割り振らない。
- TDD進行役自身を計測するときは、進行役のIDで既存の `phase`「統括」を使う。会話担当分は会話側のIDで区別し、進行役や工程担当との合算値を重ねて記録しない。
- 親工程とサブ工程で同じ使用量を合算しない。親工程や作業チャット全体の小計を残す場合は、内訳との重なりを示す。キャッシュや推論の内訳を総数へ重ね足ししない。

ログには使用量と照合に必要な情報を残す。プロンプト・応答本文、会話全文、認証情報、実際の絶対パスや個人アカウント識別子は転記しない。

[Codex CLIの使用量イベント](https://developers.openai.com/blog/eval-skills) · [Codex App Server](https://learn.chatgpt.com/docs/app-server) · [Claude Codeのサブエージェント完了情報](https://code.claude.com/docs/en/hooks#subagentstop) · [Claude Codeの使用量の集計範囲](https://code.claude.com/docs/en/agent-sdk/cost-tracking)
