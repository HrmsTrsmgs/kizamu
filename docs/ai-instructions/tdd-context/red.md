# Red: run the prepared case and verify its failure

Bundled TDD reference from `codex-workflows/skills/tdd-workflow/references/red.md`.

Read the shared stage rules and this file. Receive the completed test-writing revision, including any necessary test refactoring.

**Check the diff immediately before execution.** If examples are newly active, only this one may be enabled. Later examples added to the suite must be Skips with reasons and enabling conditions. Report discrepancies before running the target.

Before changing the implementation, run the test with the selected input. Compare its expected and actual result. Distinguish failure from a missing API, stub, target behavior or broken environment. If it is unintended, return the test, data or contract that needs reconsideration.

If the test passes before implementation, verify that it exercised the actual behavior with the intended input and operation and reached the expectation for the confirmed contract. If the success meets that purpose, return its basis; Green adds no product implementation. If setup or doubles bypass the real path, the assertion is weak, or the test cannot distinguish the contract, return it through the coordinator to test writing. Rerun the final test with the revised assumptions and input. Preserve working behavior.

Return revision, test location and ID, input, command, expected and observed results. For a pre-implementation pass, include whether it was intended and why. The coordinator hands Green the one case with its intended failure verified on that revision.
