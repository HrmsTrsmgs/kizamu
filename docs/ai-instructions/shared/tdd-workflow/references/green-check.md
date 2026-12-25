# Check Green for unnecessary changes

Read the shared rules and this file. Use the Red case, contracts, baseline, starting diff, pre-Green state, submission and results. Keep shared worktree and tests read-only.

## Verify necessity

Verify the baseline commit and starting diff. Independently review every changed line from test preparation through Green on first submission.

Map additions, edits and deletions to the failed expectation, existing contracts or execution prerequisites. For existing contracts, require active regressions predating the change at the same caller boundary.

- Return changes exposing independent out-of-scope operations, even by delegation, based on the diff alone (e.g. enabling add/update on a new store for a list-only Red). A successful probe cannot justify them.
- Preserve other inputs naturally handled by a required standard API. Later Skips, retroactive tests, similar logic in other APIs and plausible design cannot establish necessity.

### Evidence per decision

Never approve by precheck or counts alone. Return clear excess or contract violations directly from the diff.

**Restore and test each runtime operation changed in Green individually.**

- Enumerate by syntax, even inside new functions. Separate branches, calls, assignments, state changes and each condition term.
- Remove additions, revert edits and restore deletions. Never invent substitutes. Explain any minimal inseparable group. Group results cannot establish individual necessity.
- Exclude compiler-only markers such as `required`, `init` and nullable annotations from trials. Check contract changes and executable accessor logic.

1. Confirm **this Red and related active regressions** pass on the submission for each operation. Keep the standard Green regression run without repeating it per trial.
2. Restore one operation to its pre-Green state in a fresh isolated copy of the submission. Keep tests, inputs and conditions identical. Discard trials altering other operations or protections.
3. Automate enumeration, restoration, execution and aggregation where possible. Batch by test selection and judge individually. Reuse results only for identical trial code, tests and conditions.

| Trial result | Decision |
| --- | --- |
| Corresponding expectation fails | Evidence for retaining the change |
| All selected tests pass normally | Return to Green unless separate evidence proves necessity, such as an execution prerequisite |
| Unrun tests, abnormal exit, unrelated failure or insufficient evidence | Withhold acceptance. Report reason and stopping point. Setup, environment and compiler failures cannot prove contract violations |

Record the submission and conditions once. Log each operation or term with location, restoration, tests, submission results and the failing test IDs, inputs, expected and actual results or “no failures”. Justify reuse and exceptions.

### Run checks on temporary copies

With `codex-workflows` in the development folder, PowerShell 7 can test one term or several sharing tests. Adjust the filter. Require UTF-8, unique conditions and removal sites, and self-contained verification inside each copy.

Use a Git-root-relative path, trusted executable and arguments. Tracked files use worktree contents. Check the submitted diff and specify necessary untracked files including new tests via `-IncludeUntracked`.

```powershell
$rows = & ./codex-workflows/scripts/ai/Invoke-GreenCheck.ps1 -Repository $worktree `
    -Path src/Example.cs -Condition 'a && b && c' -Remove 'b && ' `
    -Command 'dotnet', 'test', 'tests', '--filter', 'FullyQualifiedName=Tests.Current|FullyQualifiedName=Tests.Related'
$rows | Select-Object Index, Expression, ExitCode
```

- Default execution is serial. Use e.g. `-ThrottleLimit 2` only when variants cannot interfere through shared outputs or external state.
- The helper only deletes the specified portions. Compare each selected term with `Expression` to verify all single omissions.
- Check `Output` and `StandardError` for baseline success (`Index = 0`), test IDs, counts, expectations reached and failures per variant. Exit codes alone cannot establish success. Baseline failure leaves variants unrun.
- Without this helper, perform the same checks on temporary copies.

### Report and recheck

Return revision, retention reasons, excess or unsupported items, trial summary and record reference. Explain missing trials. Withhold acceptance on unresolved technical issues and provide evidence. The coordinator routes fixes to the same Green worker.

On resubmission verify previous findings, every line changed since and affected areas against evidence. Skip verified unaffected areas. Repeat the full initial scope if prior revision or impact is unclear. Reuse results only under identical revision and conditions.
