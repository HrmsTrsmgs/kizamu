# RGR token usage

## Current common policy (2026-12-19.4 / TDD 2026-12-19.2)

Apply this section before older instructions on the same topics. Preserve project-specific requirements.

For each delegated phase, log the actual model and reasoning effort from launch/result evidence, not inferred requested values. Compare with the governing assignment, including overrides. Flag mismatches and missing evidence separately. Hold dependent stages for unverified mandatory prerequisites such as assessment floors. Avoid duplicate logging of the same run.


Bundled TDD reference from `codex-workflows/skills/tdd-workflow/references/usage.md`.

For each run of a phase or subphase, the coordinator appends tool-reported usage to the task log. Record test-refactoring assessment, cleanup and reassessment, the Green check, and retries after handback separately. Use the same procedure when the coordinator performs the phase.

## Log and fields

Append one UTF-8 JSON Lines record per completed run to `_ai-work-files/<repository>/<task>/rgr-token-usage.jsonl` under the development folder outside Git. Reuse the log when resuming. At each work-chat handoff, report its relative path, cycle IDs handled in that chat, and the worktree's relative path, branch and verified HEAD.

- `cycle`, `phase`, `subphase`, `attempt` identify the cycle, parent phase, subphase and run number. Use `null` for `subphase` when running the parent phase directly.
- `recorded_at`, `status`, `runtime`, `model`, `effort` give the recording time, outcome, environment and actual model and reasoning setting.
- `work_chat_id` identifies the chat coordinating the phase: the chat or session ID of the TDD coordinator that directly launched the worker. After moving to another chat, use its ID on subsequent lines. If unavailable, use `null` and explain in `note`.
- `worktree` identifies the repository, base folder, path relative to it, branch and HEAD at execution. Use the new worktree's details on subsequent lines if work moves.
- `source`, `run_id`, `scope` identify the measurement source, traceable worker run and aggregation scope. In `usage`, preserve the original field names and only the reported counts. Include input, output, cached, reasoning and total counts when available.
- Omit unavailable breakdowns. If no usage can be attributed to the run, still append its record with `usage: null` and the reason in `note`.

Example with fictitious identifiers and counts:

```jsonl
{"cycle":"RGR-001","phase":"テスト記述","subphase":"リファクタリング判定","attempt":2,"recorded_at":"2026-12-04T10:00:00+09:00","status":"完了","runtime":"Codex","model":"gpt-6.2-sol","effort":"high","work_chat_id":"chat-example","worktree":{"repository":"example-repo","base":"開発用フォルダー","path":"_worktrees/example-repo/example-task","branch":"example-task","head":"0123456789abcdef0123456789abcdef01234567"},"source":"turn.completed.usage","run_id":"run-002","scope":"この実行","usage":{"input_tokens":1000,"output_tokens":200}}
```

## Log Codex usage alongside Git status

From the development folder with `codex-workflows` available, use PowerShell 7. Supply the Git root, coordinating chat ID, unique worker turn ID and session file.

```powershell
$state = & ./codex-workflows/scripts/ai/Write-RgrStage.ps1 -DevelopmentRoot . -Worktree $worktree `
    -Task archive -Cycle RGR-01 -Phase Green -Status 完了 -WorkChatId $chatId `
    -TurnId $turnId -SessionFile $sessionFile
$state | Select-Object Recorded, Branch, Head, Changes
```

Use `-Subphase` for subphases, a fresh turn ID and `-Attempt` for retries. Log after completion. A repeated turn ID in the same log returns false for `Recorded` and leaves even unmeasured rows intact. Use Git status for staged, unstaged and untracked changes and inspect relevant diffs as needed.

Use for one completed turn per phase execution. If the session file is unknown, omit `-SessionFile` and provide known `-Model` and `-Effort`. Unavailable usage records a reason and `usage: null`. For unidentified turns, combined phases or missing scripts, use the format above.

## Collection and aggregation

- Prefer usage metadata attributable to the run. Possible sources include `usage` on Codex CLI `--json`'s `turn.completed` event and App Server's `thread/tokenUsage/updated`, when available. If existing Claude Code `SubagentStop` metadata is available, identify the matching subagent record and use only readable fields. When already using an SDK, use result or message usage if it corresponds to the run.
- Deduplicate notifications for the same run by run or message ID. Use deltas of cumulative counts only with start and end readings for the same scope. Record inseparable totals once with their scope. Never apportion them to individual phases.
- Record coordinator usage with its own ID and the existing phase 「統括」. Track the conversation agent under its own ID and never double count shared totals.
- Avoid double counting between phases and subphases. Identify overlap when recording phase or chat subtotals. Never add cached or reasoning counts on top of totals that already include them.

Record only usage and information needed to reconcile it. Omit prompt and response text, chat transcripts, credentials, actual absolute paths and personal account identifiers.

[Codex CLI usage events](https://developers.openai.com/blog/eval-skills) · [Codex App Server](https://learn.chatgpt.com/docs/app-server) · [Claude Code subagent completion](https://code.claude.com/docs/en/hooks#subagentstop) · [Claude Code usage scopes](https://code.claude.com/docs/en/agent-sdk/cost-tracking)
