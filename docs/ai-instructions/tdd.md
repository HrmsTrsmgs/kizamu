# TDD entry point

Check [the required versions](../../AGENTS.md#active-common-guidance). Use the matching `tdd-workflow` skill or the [bundled coordinator guide](tdd-context/run.md). Follow [project constraints and records](../../AGENTS.md). The coordinator reads the chosen run guide and model policy. A delegated worker reads only the same source’s [shared stage rules](tdd-context/common.md) and its assigned phase. Use one source for reviews, commit approval and stopping points.

- [Write tests or unskip a case](tdd-context/test-writing.md)
- [Red](tdd-context/red.md)
- [Green](tdd-context/green.md)
- [Refactor](tdd-context/refactor.md)
- [Model policy before starting a stage](tdd-context/models.md)

## Model assignment and handoffs

All coordinator settings here refer to the dedicated TDD coordinator.

When delegating in Codex, these rules take precedence with both the installed shared skill and the bundled reference.

| Role | Model and reasoning level |
| --- | --- |
| Test writing and enabling or registering Skip tests | Use the coordinator's model ID. Use `high` when the coordinator's level is `medium` or lower. Otherwise use the coordinator's level. |
| Red | Use an available Luna-family model at `medium` when that combination can be launched. Otherwise use the coordinator's model ID and reasoning level. |
| Green check | Use the coordinator's model ID at `medium`. |

Give the test writer the behavior and settled contracts, along with known locations, identifiers and contracts of relevant tests, corresponding Skip tests, and references to related Arrange helpers and test data. Reuse tests for the same contract and setup for the same preconditions to prepare the one case.

Give the refactoring assessor the baseline, pre-existing changes, target revision, assessment scope, contracts to preserve and relevant tests. For reassessment, give the updated revision to the same assessor, who checks their earlier findings against that revision.

## Waiting for subagents

Continue independent work when available. When the result is needed, use an interruptible wait of up to 60 minutes. Set timeout_ms to 3600000 for wait_agent. Wait for multiple required agents together when supported.

Act on completion, failure, or decision requests. Ask the user when their decision is needed. If a timeout brings no change, wait again with the same limit. Check status or logs when there is a concrete sign of interruption or a missed message.
