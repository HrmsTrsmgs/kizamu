# Claude Code model policy

Default to the latest Claude Sonnet for a new TDD coordinator unless the user or project specifies otherwise. For a running coordinator use its effective settings.

Specify models by family name (Claude Code aliases such as `sonnet` and `haiku`) to use the latest version at launch. Omit version numbers.

| Role | Model | Effort |
| --- | --- | --- |
| Default coordinator | `sonnet` | `medium` |
| Test writing, enabling/registering Skips, Red, implementing refactoring (tests, post-Green, standalone) | Coordinator's model | Coordinator's effort |
| Green | `haiku` | `medium` |
| Check Green for overimplementation | `sonnet` | `high` |
| Assess and reassess test, post-Green and standalone refactoring | Higher of `sonnet` and coordinator model | Higher of `high` and coordinator effort |

If the higher assessment model cannot launch, report why and try `sonnet` at the required effort. The minimums also apply to coordinator fallback.

If no eligible reviewer is available, report the assessment as unperformed and defer dependent stages.

## Verify at launch

Use ordinary subagents without inherited history.

- Custom definitions may use `model: inherit` for the coordinator’s model.
- To fix the family specify the listed name in the definition.
- Set `effort` in the definition or via supported launch options.

Verify the model actually used belongs to the listed family. Report a different family. Version differences within a family are not mismatches.

If effective `effort` is unknown (e.g. `auto`) or an environment variable, managed setting or entitlement prevents the required combination, report the stage and reason and follow [coordinator fallback](../models.md).

[Model and effort settings](https://code.claude.com/docs/en/model-config#adjust-effort-level) · [Subagent configuration](https://code.claude.com/docs/en/sub-agents)
