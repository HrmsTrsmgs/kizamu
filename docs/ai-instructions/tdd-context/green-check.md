# Green check: justify the implementation

Read the shared stage rules and this file. Use the one Red case, confirmed existing contracts, baseline revision and starting diff, submitted Green diff and verification. Treat the shared worktree and tests as read-only.

## Verify necessity

Compare the base commit and pre-existing changes at cycle start. Review the whole new diff from test preparation through Green to determine independently of the Green worker which operations are necessary and which exceed scope. Justify each independent added or changed operation (e.g. condition, branch, data item, sort or conversion) by the observed failing expectation, existing behavior to preserve or setup/processing necessary for those results.

Return changes that enable an out-of-scope independent operation at a new entry point, including by delegation. For a claimed existing contract, verify prior behavior at the same caller boundary and the active existing test that protects it.

For each added or changed explicit decision, return one line naming its location, the active test ID and input that require it, the observed failure with only that part removed or reverted, and the result on the target revision. Handle each listed alternative, including array entries, separately.

Except for compound conditions, reuse an observed individual Red or equivalent run under the same conditions when it directly accounts for that item in the final diff. Where evidence is missing, remove or revert just that part in a temporary copy and run the target and relevant regressions with tests unchanged. If all pass, return the change as unnecessary. If an expectation breaks, record the case and actual result. If compilation or setup stops execution, report how far it reached; necessity remains unverified.

Check that added processing and passed state serve this contract or existing behavior and whether standard features could replace them. Reproduce the baseline and verification conditions in a temporary copy for removal/substitution experiments. Keep the shared tree intact. Avoid retroactive tests to justify independent untested specifications.

### Always test each term of compound conditions by omission

For every compound condition added or changed in Green, test each term even if inspection or Red evidence suggests it is necessary. Start each trial from the same submitted Green state in a temporary copy. Remove only one term and run the current test and required regressions without changing tests or execution conditions.

Include the revision and baseline results. For each omitted location and term, report one row listing the tests run and each failing test’s ID, input, expected and actual results, or “no failures”. Report why and where a run was blocked or skipped. Distinguish environment and compilation errors from contract failures. Never pass unverified items.

Return terms with no failures to Green unless concrete independent evidence shows why they are necessary, e.g. an execution prerequisite. Include that evidence. Never justify speculative implementation with tests added afterward.

### Run checks on temporary copies

From the development folder with `codex-workflows` available, use PowerShell 7 and a Git-root-relative path. Check the submitted diff and include required untracked files, including new tests, via `-IncludeUntracked`. Tracked files use worktree contents.

```powershell
$rows = & ./codex-workflows/scripts/ai/Invoke-GreenCheck.ps1 -Repository $worktree `
    -Path src/Example.cs -Condition 'a && b && c' -Remove 'a && ', 'b && ', ' && c' `
    -Command 'dotnet', 'test', 'tests'
$rows | Select-Object Index, Expression, ExitCode
```

Use only when the condition and removal sites are unique in UTF-8 source and the same verification works entirely inside each copy. Supply a trusted executable and arguments. Execution is serial by default. Use e.g. `-ThrottleLimit 2` for independent variants with no shared outputs or interfering external state.

Only specified omissions run. Compare every original term with `Expression` to verify complete single-term omissions. Check baseline success (`Index = 0`), test IDs, counts, assertion reachability and failures in `Output` and `StandardError` for each run. Exit codes alone are insufficient. A failed baseline leaves variants unrun. If unavailable, perform the same checks on temporary copies.

### Report and recheck

Return the target revision, reasons to retain changes, unnecessary or unsupported items, observations and conditions. If revision is needed, the coordinator sends it to the same Green worker. Recheck the affected parts and evidence on resubmission, reusing observations for unchanged revisions and conditions.
