# Codex model policy

Follow the [model policy](../models.md). Select both values from the row for this phase. Explicit user or project instructions take priority. Switching coordinators leaves the table unchanged.

| Role | Model ID | Reasoning effort |
| --- | --- | --- |
| Overall test design, writing, Skip registration and content review | `gpt-6.2-sol` | `high` |
| Activate an existing Skip unchanged | `gpt-6.1-terra` | `medium` |
| Red, Green | `gpt-6-luna` | `medium` |
| Green check | `gpt-6.1-terra` | `medium` |
| Difficult technical judgments in Green checks | `gpt-6.2-sol` | `medium` |
| Assess and reassess test, post-Green or standalone refactoring | `gpt-6.1-terra` | `high` |
| Perform test, post-Green or standalone refactoring | `gpt-6.1-terra` | `medium` |

Return activation to the writer for specification review or test edits. Compare the diff and evidence, then send only unresolved technical questions to Sol. Send open requirements and approvals to the conversation owner.

Keep [roles separate](../run.md) even with identical settings. Check launch permissions and compare actual settings with the applicable row at each phase start.

Even during fallback, refactoring assessment and reassessment require at least Terra and `high` effort. A Luna coordinator cannot double as the independent Green checker. Report unmet requirements and skipped checks with reasons. Hold dependent stages. For other launch failures follow the [shared fallback](../models.md).

[Official Codex subagent guide](https://learn.chatgpt.com/docs/agent-configuration/subagents)
