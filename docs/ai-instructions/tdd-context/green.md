# Green: pass this Red case directly

Bundled TDD reference from `codex-workflows/skills/tdd-workflow/references/green.md`.

Read [shared stage rules](common.md) and this file as your only workflow instructions. Use the single final test after test refactoring, its observed pre-implementation failure on that revision, confirmed contracts, current code and related tests, verification method and mandatory constraints. Exclude full requirement lists, future candidates, unadopted APIs, Red discussions and Refactor plans.

Return to the coordinator before editing if the test differs from the refactored final version, spans independent examples, or lacks an identifiable failure on that revision. Identify the direct cause, make the smallest change and rerun Red's test with the same input. Constant returns, special cases, temporary duplication or awkward code are acceptable when they meet the case and existing contracts. Do not deliberately replace obvious existing logic with hardcoding.

Focus on passing this one case. Avoid preemptive inputs, branches, state transitions, exceptions, concurrency, disposal guarantees, retries, recovery, extensibility, sharing or abstraction. Do not select a slice from a planned complete implementation or pursue general correctness or an exhaustive visual review here.

Preserve natural behavior when existing logic or standard APIs also handle other inputs. Scrutinize only decisions explicitly added or changed in the production diff. Avoid contrivances to keep future tests failing. If an existing Skip or out-of-scope test datum would need modification, report why before editing. Leave future Skips unread for the purpose of predicting whether they pass.

Keep expectations and external contracts intact. Never make Green by deleting, skipping or excluding a test. Stop for an indispensable undecided contract. Return suspected test errors without unilateral repair. If a specification change breaks another test, distinguish an old contractual expectation from a regression against the confirmed contract. Record a separately observed failure on the target revision under the shared rules, finish this Green, and return it to the coordinator.

If you think of a separate example for a confirmed contract with no test or verified failure on the target, send the smallest example, rationale and activation condition to the coordinator. The test writer registers the Skip. A regression observed on the target from this implementation goes to Red after Green if it is a separate case. Fix this Red's known failure in this Green.

## Reusing code

For copied, moved or shared code, examine each condition or operation newly reached at the destination. Check whether the current test requires it or it follows naturally from the requirement. Passing tests at the original site do not establish necessity at the new one.

## Handoff

Briefly flag potential needs and unverified behavior with reasons. Avoid expanding the candidate list, premature design or defending excessive implementation.

Return the uncommitted diff, final results, and justification for added or changed decisions and main operations. If you tested omission/substitution, identify the change, test, observation and what was retained. Revisit items Green check found unnecessary or unsupported within this Red. Stop on handoff. The coordinator decides when to bring the work to human review.

If the coordinator returns the case, supply the missing observations and corrections for the same Red, then return the updated diff and final results.
