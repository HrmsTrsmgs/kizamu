# Shared stage rules

## Scope

- Read only these rules and your stage instructions. Follow applicable AGENTS, safety, Git and technology rules. Skip coordinator and other stage procedures, past discussions, rejected options, candidate lists and model selection debates.
- Locate relevant passages by search and diff. Read whole files only when excerpts cannot settle the question.
- Green checks, refactoring assessments and cleanup cover the current changes. Consult surrounding specs, code and tests only as needed. Standalone refactoring follows the request. Explicit full reviews cover every line in scope.
- Edit one worktree sequentially, preserving existing changes. Serve one stage without consulting peers or delegating further.
- For tests and builds, use completion signals or match both process and outer tool waits to expected runtime. Avoid one-second polling. Respond to blocked input or failure and retain required checks.
- Separate requests, confirmed contracts, proposals and unknowns. If a required external contract is undecided, stop and return only the decision needed.

## Before changing production code

Identify an active test for each proposed feature, fix or refactor. Prepare one first if missing. A Skip alone cannot justify editing production code.

- Retain the active test and commit any pending edits or additions to it with the production change. When consolidating or reorganizing, verify another active test preserves the conditions, action and expected result.
- Distinguish temporary diagnostics from supporting tests. Never weaken or delete tests to suit implementation. Report suspected errors without editing.

## When another failure is found

- Fix and retest regressions in the stage that introduced them.
- For an independent breach of a confirmed contract, record revision, test or reproduction, input, expected and actual results. Finish the current stage within scope and return evidence and diff. The coordinator selects one case for the next Red, starting with test preparation.
- Stay on course for the chosen failure, deliberate omissions in temporary copies and environment or setup errors. Follow Skip rules for unverified ideas.

## Tests and Skips

During test writing, design the public contract for new behavior (e.g. Domain or ViewModel), operations and observable state. A missing API alone never blocks progress. Separate business expectations needing agreement from design proposals.

Each Skip needs a compilable body with real actions and expectations at the responsible boundary, a reason and an activation condition. Empty or name-only cases are notes, never completed tests. Define inner state contracts before expressing them through UI Skips.

Distinguish placeholders and test responses from implemented behavior. Track body written, compilation, intended failure and expectation reached separately. Report expectations as unreached if setup or a placeholder exception stops an enabled Skip.

## Verification and reporting

- Green and its checker can skip exhaustive upfront impact analysis. Verify the target and required regressions, distinguishing passed, failed, skipped and unrun tests. Green runs project default regressions and investigates failures.
- At Green and Refactor completion and before committing code, normally run all tests for affected implementations. Narrow only if dependencies and execution paths show the rest is unaffected. Explain why. Time alone never suffices.
- Reuse results under identical revision, settings and conditions across handoffs. For long builds or tests use completion notices or proportionate waits. Avoid one-second polling.
- Before closing Green or Refactor, apply shared AGENTS coverage guidance. Assess whether 100% coverage is feasible for all code changed in that stage. Report measurements, uncovered or unmeasured areas, reasons and checks. Respect scope and confirmed contracts.

## Handoff

Leave changes uncommitted. Briefly report artifact locations, test results, stopping reason and issues to the coordinator. Include available runtime IDs, token counts and aggregation scope. Omit guesses and lengthy reasoning histories.

Phase workers never stage, commit, push, open PRs, merge or publish. Staging and committing require human inspection of the diff (e.g. in the IDE) and approval. With the required permissions, the general worker handles these operations in Codex, the coordinator elsewhere.
