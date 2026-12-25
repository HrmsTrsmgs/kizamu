# RGR token usage

The coordinator is responsible for logging tool-reported usage for every phase and subphase run. Record test-refactoring assessment, cleanup and reassessment, the Green check, and retries after handback separately. Do the same for coordinator fallback.

In Codex an existing routine general worker may combine logging and settings checks with Git checks. Use one writer per run. The coordinator retains phase decisions and records directly if delegation is unavailable or costlier.

## Check model and effort in Codex

- For each coordinator or phase worker, the launcher identifies the governing row and any override’s scope and duration. Compare launch arguments and actual settings separately against that assignment. Reuse launch evidence.
- When using logs, match the session and turn. Programmatically compare `token_usage_record.payload.model` and `turn_context.payload.effort` for that run with the expected pair. Never fill gaps with another worker, a prior turn or requested values.
- Skip match-only notifications. On mismatch return role, expected and actual values to the launcher and follow the [model policy](models.md). Report missing evidence as 未確認. Hold dependent phases for unverified prerequisites such as assessment floors. Otherwise a missing log alone need not block work.

## Log and fields

Append one UTF-8 JSON Lines record per completed run to `_ai-work-files/<repository>/<task>/rgr-token-usage.jsonl` in the development folder outside Git. Reuse it when resuming.

At each work-chat handoff, report the log's relative path, cycle IDs handled in that chat, and the worktree's relative path, branch and verified HEAD.

- `cycle`, `phase`, `subphase`, `attempt` identify the cycle, parent phase, subphase and run number. Use `null` for `subphase` when running the parent phase directly.
- `recorded_at`, `status`, `runtime`, `model`, `effort` give the recording time, outcome, environment and actual model and reasoning setting.
- `work_chat_id` is the chat or session ID of the TDD coordinator that launched the worker directly. After moving to another chat, use its ID on subsequent lines. If unavailable, use `null` and explain in `note`.
- `worktree` identifies the repository, base folder, path relative to it, branch and HEAD at execution. Use the new worktree's details on subsequent lines if work moves.
- `source`, `run_id`, `scope` identify the measurement source, traceable worker run and aggregation scope. In `usage`, preserve the original field names and only the reported counts. Include input, output, cached, reasoning and total counts when available.
- Omit unavailable breakdowns. If no usage can be attributed to the run, still append its record with `usage: null` and the reason in `note`.

This example uses fictitious IDs and counts.

```jsonl
{"cycle":"RGR-001","phase":"テスト記述","subphase":"リファクタリング判定","attempt":2,"recorded_at":"2026-12-04T10:00:00+09:00","status":"完了","runtime":"Codex","model":"gpt-6.1-terra","effort":"high","work_chat_id":"chat-example","worktree":{"repository":"example-repo","base":"CODEX_HOME","path":"worktrees/example-task/example-repo","branch":"example-task","head":"0123456789abcdef0123456789abcdef01234567"},"source":"turn.completed.usage","run_id":"run-002","scope":"この実行","usage":{"input_tokens":1000,"output_tokens":200}}
```

## Log Codex usage alongside Git status

From the development folder with `codex-workflows` available, use PowerShell 7. Supply the Git root, coordinating chat ID, unique worker turn ID and session file.

```powershell
$state = & ./codex-workflows/scripts/ai/Write-RgrStage.ps1 -DevelopmentRoot . -Worktree $worktree `
    -Task archive -Cycle RGR-01 -Phase Green -Status 完了 -WorkChatId $chatId `
    -TurnId $turnId -SessionFile $sessionFile
$state | Select-Object Recorded, Branch, Head, Changes
```

Use this method when a worker's completed turn maps to one phase. Set `-Subphase` for subphases, and use a fresh turn ID and `-Attempt` for retries. Log after completion.

If the session file is unknown, omit `-SessionFile` and provide known `-Model` and `-Effort`. Unavailable usage records a reason and `usage: null`. For unidentified turns, combined phases or missing scripts, use the format above.

A repeated turn ID in the same log returns false for `Recorded` and leaves even unmeasured rows intact. Use Git status for staged, unstaged and untracked changes. Inspect relevant diffs as needed.

## Collection and aggregation

Prefer usage metadata attributable to the run.

| Environment | Source |
| --- | --- |
| Codex CLI | `usage` from `turn.completed` in `--json` output |
| App Server | `thread/tokenUsage/updated` |
| Claude Code | Find the relevant subagent via existing `SubagentStop` metadata and use only readable fields |
| Existing SDK | Results or messages attributable to this run |

### Prevent double counting

- Deduplicate notifications for the same run by run or message ID. Use deltas of cumulative counts only with start and end readings for the same scope. Record inseparable totals once with their scope. Never apportion them to individual phases.
- When measuring the TDD coordinator's own usage, record it under its ID with `phase` set to `統括`. Distinguish conversation usage by its own ID and do not duplicate totals that include coordinator or worker usage.
- Avoid double counting between phases and subphases. Identify overlap when recording phase or chat subtotals. Never add cached or reasoning counts on top of totals that already include them.

Record only usage and information needed to reconcile it. Omit prompt and response text, chat transcripts, credentials, actual absolute paths and personal account identifiers.

[Codex CLI usage events](https://developers.openai.com/blog/eval-skills)

[Codex App Server](https://learn.chatgpt.com/docs/app-server)

[Claude Code subagent completion](https://code.claude.com/docs/en/hooks#subagentstop)

[Claude Code usage scopes](https://code.claude.com/docs/en/agent-sdk/cost-tracking)
