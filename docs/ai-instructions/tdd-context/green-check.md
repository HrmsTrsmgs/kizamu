# Green check: justify the implementation

Bundled TDD reference from `codex-workflows/skills/tdd-workflow/references/green-check.md`.

Read the shared stage rules and this file. Use the one Red case, confirmed existing contracts, baseline revision and starting diff, submitted Green diff and verification. Treat the shared worktree and tests as read-only.

## Verify necessity

Compare the base commit and pre-existing changes at cycle start. Review the whole new diff from test preparation through Green. Justify each independent added or changed operation (e.g. condition, branch, data item, sort or conversion) by the observed failing expectation, existing behavior to preserve or setup/processing necessary for those results.

For each added or changed explicit decision, return one line naming its location, the active test ID and input that require it, the observed failure with only that part removed or reverted, and the result on the target revision. Handle each term of a compound condition and each listed alternative, including array entries, separately.

Reuse an observed individual Red or equivalent run under the same conditions when it directly accounts for that item in the final diff. Where evidence is missing, remove or revert just that part in a temporary copy and run the target and relevant regressions with tests unchanged. If all pass, return the change as unnecessary. If an expectation breaks, record the case and actual result. If compilation or setup stops execution, report how far it reached; necessity remains unverified.

Check that added processing and passed state serve this contract or existing behavior and whether standard features could replace them. Reproduce the baseline and verification conditions in a temporary copy for removal/substitution experiments. Keep the shared tree intact. Avoid retroactive tests to justify independent untested specifications.

Return the target revision, reasons to retain changes, unnecessary or unsupported items, observations and conditions. If revision is needed, the coordinator sends it to the same Green worker. Recheck the affected parts and evidence on resubmission, reusing observations for unchanged revisions and conditions.
