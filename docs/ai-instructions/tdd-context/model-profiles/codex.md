# Codex model policy

Bundled TDD reference from `codex-workflows/skills/tdd-workflow/references/model-profiles/codex.md`.

When delegation is available, use these assignments.

| Role | Model and reasoning level |
| --- | --- |
| Test writing, enabling/registering Skips, test refactoring, Red | Same model ID and reasoning as coordinator |
| Green | `gpt-6-luna`, `medium` |
| Green check | `gpt-6.1-terra`, `high` |
| Refactor | Same model ID and reasoning as coordinator |
| Assess test, post-Green or standalone refactoring | Coordinator's model ID. Use `high` when its reasoning is `medium` or lower; otherwise match its level. |

Verify that the delegation tool accepts the model ID and reasoning level. Even when matching the coordinator, confirm those settings can be selected or inherited without inheriting parent conversation history.

[Codex subagents](https://learn.chatgpt.com/docs/agent-configuration/subagents)
