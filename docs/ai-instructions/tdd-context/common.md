# Shared stage rules

Read only this file and your stage document as workflow instructions. Follow applicable AGENTS, safety, Git and technology rules. Stay out of coordinator procedures, other stages, earlier discussions, rejected designs, candidate lists and model selection. Obtain required code and tests within your scope.

Edit the same worktree in sequence and preserve existing changes. A delegated worker serves one stage, without peer consultation or redelegation. Distinguish requirements, confirmed contracts, proposals and unknowns. If an undecided external contract is indispensable, stop and return only the decision needed.

Before changing production code, identify an active test for the behavior. If an intended change lacks one, prepare it first. This applies to features, fixes and refactoring. A Skip registered for later does not authorize the change. Keep the active test that justifies the production change in the resulting revision. Commit any uncommitted additions or changes to that test with the corresponding production change. If tests are reorganized or consolidated, verify that an active test still covers the same conditions, action and expected result. Treat temporary diagnostic checks separately from tests justifying the change. Preserve existing tests' strength. Report suspected test errors instead of revising or deleting tests for implementation convenience.

Fix and retest regressions in the phase that introduced them. In any stage, if the target revision violates a confirmed contract independently of this change, record revision, test or reproduction, input, expected and actual results. Finish the current stage within scope, then return the evidence and diff. The coordinator selects one case for the next Red and starts with test preparation. This switch excludes the chosen case's known failure, failures observed by intentionally removing a change in a temporary copy, and setup/environment errors. For an idea without an observed failure, follow Skip registration rules.

Design the public contract carrying new behavior (e.g. Domain or ViewModel), the operations and the observable state during test writing. A missing API alone need not stop work. Separate business expectations needing agreement from design proposals.

A Skip also needs compilable operations and assertions at the proper boundary, a reason and a condition to enable it. Empty or name-only cases are candidate notes. Establish inner state contracts before attempting to express them through UI Skip tests.

Distinguish compilation placeholders and test-double responses from implemented behavior. If enabling a Skip stops in setup or a placeholder exception, report that the expected result was not reached. Track test body written, compilable, intended failure observed and expectation reached separately.

Green runs the project's standard regression suite and investigates failures. Neither Green nor its checker needs an exhaustive impact survey beforehand. Verify the target and necessary regressions. Distinguish pass, fail, Skip and unexecuted. At Green/Refactor completion and before committing code, normally run all tests for affected implementations. Narrow only when dependencies or execution paths show the rest is unaffected; explain why. Duration alone is insufficient. Reuse results from the same revision, configuration and conditions across handoffs.

Before closing Green or Refactor, apply the common AGENTS rules for changed-code coverage to all code changed in that stage. Assess whether 100% coverage is possible. Report measurements, uncovered/unmeasured paths, reasons and actual checks. Preserve stage scope and confirmed contracts.

Leave the diff uncommitted. Return artifact locations, test results, stopping reason and issues found concisely. Include available runtime run IDs, token counts and their aggregation scope. Skip guesses and lengthy reasoning histories. Stage and commit only after human inspection (e.g. in the IDE) and approval. The coordinator handles commits, pushes, PRs, merges and publication.
