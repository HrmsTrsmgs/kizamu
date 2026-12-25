# Model selection

The conversation owner consults this policy before selecting a coordinator. The coordinator does so before selecting workers. Respect user choices and approvals. Report unavailable or unknown settings. Avoid unsupported cost or quota claims.

## Launch the TDD coordinator

Apply explicit user and project choices by role. Changing the conversation model alone never changes the coordinator or workers.

- New user-facing TDD chats default to `gpt-6.2-sol` at `medium`. Preserve settings for existing chats and their successors.
- Use the user- or project-specified coordinator model, defaulting to `gpt-6-luna`. Fix coordinator effort at `medium` on launch, resumption and model changes, independent of conversation effort.

Verify effective settings. If fixed effort is unavailable, explain why and never proceed at another effort. Claude Code uses its environment defaults.

Use the applicable environment’s role table. Fixed Codex rows are independent of the coordinator. Only relative rows such as “same as lead” (「統括」) use the coordinator’s effective settings. Respect assessment floors.

## Switch the coordinator

For “TDD担当をAstraに変更” or similar requests, change only the coordinator model under environment effort rules. Keep it until changed in this chat unless duration is specified.

Settings-only requests apply at next delegation without starting work. Report unsupported settings without substituting unilaterally.

When replacing a coordinator to clear history, preserve the selected model and effort. For either a model change or a replacement during work, proceed in order.

1. Stop the old coordinator from starting stages. Confirm all work including workers has stopped.
2. Without parent history, pass decisions and reasons, tree, branch, HEAD, diff, stage, verification, open issues, stopping points, approvals and next action.
3. The new coordinator verifies settings and work state, then reassigns workers using the current role table. Preserve stops and approvals.

## Select the environment

Use the project's model policy or exactly one profile matching the coordinator's environment, [Codex](model-profiles/codex.md) or [Claude Code](model-profiles/claude-code.md). Other installations can change that reference while reusing shared stages and responsibilities.

- Delegate only from capable coordinators to launchable models. Verify IDs, effort support and permissions in actual tools regardless of model family.
- In Codex set `model` and `reasoning_effort` from the applicable row and `fork_turns: "none"`. Match role and current settings on reuse, replacement and handback. Carry explicit overrides with scope and duration. Prior use alone grants no override.
- Match arguments to the table before launch. Verify actual settings via launch data or [run records](usage.md). Report mismatches, hold reuse and the next phase, stop the worker and descendants, then hand off at the correct settings. Preserve pending changes and approvals. Revisit affected assessments and checks.
- Obtain missing evidence. Verify effective settings even when Claude Code defaults are implicit. Keep selection discussions away from workers and avoid frequent mid-stage switches.

## Fallback

Report unavailable combinations, reasons and actual isolation. If the coordinator cannot launch, the conversation agent takes over. For unavailable workers, the coordinator substitutes only where its current settings meet the profile requirements. Delegation failure alone never warrants stopping or switching models.

Honor profile assignments and assessment floors. Follow stages sequentially, including assessments and checks. Read current instructions. Preserve test-first order, scope, user stops, human review and commit approvals.

Delegation-specific isolation, dedicated workers and single-role constraints permit fallback. Disclose shared context without claiming isolation.
