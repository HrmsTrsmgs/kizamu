# Model selection

## Current common policy (2026-12-19.4 / TDD 2026-12-19.2)

Apply this section before older instructions on the same topics. Preserve project-specific requirements.

Codex coordinator default is `gpt-6.1-terra` at `medium`. Explicit role-specific user/project overrides prevail. Fixed phase assignments do not follow coordinator or conversation settings. Set `model`, `reasoning_effort` and `fork_turns: "none"` explicitly at launch. Compare arguments and actual settings, including replacements and reassignments. On mismatch, stop reuse and dependent phases, report, then stop the worker and descendants and hand off at the correct settings; retain changes and approvals. Preserve assessment floors.


Bundled TDD reference from `codex-workflows/skills/tdd-workflow/references/models.md`.

The coordinator reads this policy before starting stages. Delegate only from a coordinator with functioning delegation tools to models those tools can actually launch. Check supported IDs, reasoning settings and permissions in the available tools. A model family or name alone does not establish support.

## Launch and assignment

In Codex honor the user’s or project’s model choice, defaulting initially to the conversation agent’s model. Always use medium effort for the dedicated coordinator on launch, resume and model switches. Do not inherit the conversation agent’s effort. Check actual settings and report and stop if medium cannot be applied. In Claude Code use the environment defaults. Assign workers using the TDD coordinator’s actual model and effort, including any project references to 統括. Preserve fixed assignments and assessment floors. Changing the conversation agent alone does not change assignments. If coordinator launch fails, explain why and have the conversation agent coordinate. If worker launch fails, the coordinator follows the fallback rules below. Report the actual isolation achieved.

## Switch coordinators

A request such as 「TDD担当をAstraに変更」 changes only the TDD coordinator. Apply the environment-specific effort rules above. Unless a duration is given, keep settings until changed in this conversation. For a settings-only request apply them on the next delegation without starting work. Explain unavailable settings and wait for authorization before any substitution.

During active work stop new phases and confirm the old coordinator and all workers have stopped. Transfer decisions, revision, diff, phase, verification, open issues, stop point and approval scope. The replacement checks its actual settings and work state, then reassigns workers against those settings. Preserve stops and approval boundaries.

## Select the environment

Use a project-specified model policy when present. Otherwise choose exactly one profile for the coordinator's actual environment:

- [Codex](model-profiles/codex.md)
- [Claude Code](model-profiles/claude-code.md)

The workflow defines shared stages and responsibilities. Other installations can reuse it by specifying a different model policy.

Choose settings for isolated workers using the coordinator's actual settings and the environment profile. If leaving settings unspecified, verify that the intended model and reasoning level take effect at launch. If that combination cannot launch, report the limitation and use the coordinator fallback below.

If delegation is unavailable, the coordinator performs each stage sequentially at its current model and reasoning level. Include assessments and checks. Read only what the current stage requires. Preserve test-first order, allowed scope, user stopping points, human reviews and commit approvals. Delegation-specific isolation, dedicated-worker and single-role rules allow this fallback. Report that stages shared a context. Do not stop or switch models just because delegation failed.

Honor explicit user selections. Report unavailable settings or an unknown coordinator configuration. Keep within approved scope and avoid unsupported claims on costs or quotas. Obtain missing material. Keep model selection discussions away from stage workers and avoid churn during a stage.
