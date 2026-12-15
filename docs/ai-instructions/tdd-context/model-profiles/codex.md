# Codex model policy

Use the TDD coordinator’s actual settings for coordinator-based assignments.

Bundled TDD reference from `codex-workflows/skills/tdd-workflow/references/model-profiles/codex.md`.

When delegation is available, use these assignments.

| Role | Model and reasoning level |
| --- | --- |
| Test writing, enabling/registering Skips, test refactoring, Red | Same model ID and reasoning as coordinator |
| Green | `gpt-6-luna`, `medium` |
| Green check | `gpt-6.1-terra`, `high` |
| Refactor | Same model ID and reasoning as coordinator |
| Assess and reassess test, post-Green or standalone refactoring | Minimum model `gpt-6.2-sol`. Use the coordinator's model ID if it is a supported higher-tier model (for example, `gpt-6.2-astra`). Use at least `high` reasoning and preserve any higher coordinator setting. |

If the selected higher-tier assessment model cannot launch, report the limitation and check whether `gpt-6.2-sol` supports the required reasoning level. Apply the table's minimums to the [coordinator fallback](../models.md) for assessment too. If no eligible reviewer is available, report the assessment as unperformed and defer stages that depend on it.

Verify that the delegation tool accepts the model ID and reasoning level. Even when matching the coordinator, confirm those settings can be selected or inherited without inheriting parent conversation history.

[Codex subagents](https://learn.chatgpt.com/docs/agent-configuration/subagents)
