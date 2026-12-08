# Model selection

Bundled TDD reference from `codex-workflows/skills/tdd-workflow/references/models.md`.

The coordinator reads this policy before starting stages. Delegate only from a coordinator with functioning delegation tools to models those tools can actually launch. Check supported IDs, reasoning settings and permissions in the available tools. A model family or name alone does not establish support.

## Select the environment

Use a project-specified model policy when present. Otherwise choose exactly one profile for the coordinator's actual environment:

- [Codex](model-profiles/codex.md)
- [Claude Code](model-profiles/claude-code.md)

The workflow defines shared stages and responsibilities. Other installations can reuse it by specifying a different model policy.

Choose settings for isolated workers using the coordinator's actual settings and the environment profile. If leaving settings unspecified, verify that the intended model and reasoning level take effect at launch. If that combination cannot launch, report the limitation and use the coordinator fallback below.

If delegation is unavailable, the coordinator performs each stage sequentially at its current model and reasoning level. Include assessments and checks. Read only what the current stage requires. Preserve test-first order, allowed scope, user stopping points, human reviews and commit approvals. Delegation-specific isolation, dedicated-worker and single-role rules allow this fallback. Report that stages shared a context. Do not stop or switch models just because delegation failed.

Honor explicit user selections. Report unavailable settings or an unknown coordinator configuration. Keep within approved scope and avoid unsupported claims on costs or quotas. Obtain missing material. Keep model selection discussions away from stage workers and avoid churn during a stage.
