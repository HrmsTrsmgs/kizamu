# Pass the current Red case

Read only [shared stage rules](common.md) and this file for workflow. From the project's technology guidance use the Green section and only essential rules and prohibitions.

## Before editing

Use the single final refactored test, observed failure before implementation, confirmed contracts, current code, related tests, verification method and mandatory constraints. Skip full requirement lists, future candidates, unadopted APIs, Red discussions and Refactor plans.

Return to the coordinator before editing if the test differs from the final revision, covers independent examples or lacks an identifiable pre-implementation failure on that revision.

## Choose the simplest sufficient change

For each added, changed or deleted operation give its location, active test ID, input, expectation, any observed failure and submission result. For existing contracts identify active regressions protecting the same caller boundary before the change. Do not add logic based solely on later Skips, similar APIs or plausible design. Flag gaps and leave individual pre-Green restoration trials and assessment to the independent Green checker.

Identify the direct cause. Change only necessary production code. Use readily available logic and standard features. For equally simple choices prefer less added processing. Avoid cramming code or searching for alternatives just to compare.

- Constants, special cases, temporary duplication and awkward code are acceptable if they satisfy this case and existing contracts. Avoid slicing a complete design, pursuing general correctness or exhaustive inspection.
- Never anticipate inputs, branches, transitions, exceptions, concurrency, disposal guarantees, retries, recovery, extensibility, sharing or abstractions.
- For each proposed term, identify what changes without it in this case or an active regression test. Require evidence or an essential execution prerequisite. Reuse that reasoning at handoff. Leave systematic omission tests to the independent checker.
- Inspect added or changed decisions and newly available independent operations. Preserve natural handling of other inputs by logic or standard APIs. Avoid contrivances to keep future tests failing.
- Report reasons before editing existing Skips or unrelated test data. Never read future Skips to predict success.

## Reusing code

For every condition or operation newly reached through copying, moving or sharing, verify that the current test requires it or it follows naturally. Passing tests at the original site cannot justify reuse.

Expose no independent operation at a new entry point, even by delegation, unless this Red or an existing contract requires it.

If a new type must implement unrelated interface members, declare only minimal stubs needed to compile. Use `throw new NotImplementedException()` in C#. Defer implementation including delegation until the corresponding Red. Never redirect existing contracts to stubs.

## Compare before submission

The same Green worker compares active test expectations with added, changed or deleted conditions, references, calls, public operations, state changes and side effects since Green started. Include new files and exclude pre-existing changes.

From the worktree root, use PowerShell 7 with `$tools` pointing to `codex-workflows`. Select the relevant test and setup lines. The helper uses Roslyn for C# or project TypeScript.

```powershell
$r = & $tools/scripts/ai/Compare-Green.ps1 -Path src/Item.cs -Revision HEAD -TestPath tests/ItemTests.cs -TestLines 12-28
$r | Format-List AssertionHints, Before, After
$r.Changes | Format-Table -Wrap
```

For prior local edits replace `-Revision HEAD` with `-Before` and the pre-edit copy. Use `-NewFile` for additions. For unsupported languages, missing tools or parse failures, search the scoped diff for the same comparison and report limitations.

Recheck excess operations using approximate assertion counts, removed and added syntax counts and names absent from tests. Nested or repeated operations distort counts. Never decide by numbers or names alone. Check arguments, deletions and delegated side effects in the diff. Remove excess, repeat comparison after edits and flag unresolved items with reasons for independent review.

## Verification

Skip exhaustive upfront impact analysis. After editing, repeat Red's test with identical input, run default regressions per shared rules and investigate failures. Never fit expectations or external contracts to code, delete, skip or exclude tests to pass.

- Stop if an essential contract is undecided. Return suspected test errors without editing.
- If a spec change breaks another test, distinguish obsolete expectations from regressions. Fix and retest regressions introduced here.
- Record independent breaches of confirmed contracts per shared rules. Finish Green before reporting them.
- For another confirmed contract with no test or observed failure on this revision, send the smallest example, expected result and basis, reason and activation condition to the coordinator. The test writer registers the Skip.

## Handoff

Return the uncommitted diff, precheck findings, final results and reasons for changes to decisions and key operations. For any trials, report changes, tests, observations and what remained.

Briefly flag potential needs and unverified behavior with reasons. Avoid investigating or designing more candidates or defending excess implementation.

Stop on submission. The coordinator decides when human review starts. On return, revisit unnecessary or unsupported items within this Red, supply missing observations and fixes, then resubmit the diff and final results.
