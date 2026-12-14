# Green: pass this Red case directly

Read [shared stage rules](common.md) and this file as your only workflow instructions. Use the single final test after test refactoring, its observed pre-implementation failure on that revision, confirmed contracts, current code and related tests, verification method and mandatory constraints. Exclude full requirement lists, future candidates, unadopted APIs, Red discussions and Refactor plans.

Return to the coordinator before editing if the test differs from the refactored final version, spans independent examples, or lacks an identifiable failure on that revision.

Follow the Green section of the project's selected technology guidance. Focus on rules and prohibitions essential to this change. Identify the direct cause and make a simple change limited to the production code needed to pass this case. Use readily available existing logic or standard features. For equally simple options, prefer the one that adds less processing. Avoid compressing code for brevity or searching for alternatives just to compare them. Constant returns, special cases, temporary duplication or awkward code are acceptable when they meet the case and existing contracts.

Before adding a condition, identify which result of the current case or an active regression test would change without each term. Omit terms with no such evidence or essential execution prerequisite. Reuse this reasoning at handoff and leave systematic omission testing to the independent Green check.

Focus on passing this one case. Avoid preemptive inputs, branches, state transitions, exceptions, concurrency, disposal guarantees, retries, recovery, extensibility, sharing or abstraction. Do not select a slice from a planned complete implementation or pursue general correctness or an exhaustive visual review here.

Preserve natural behavior when existing logic or standard APIs also handle other inputs. Check added or changed decisions and newly available independent operations. Even through delegation, expose no independent operation at a new entry point unless this Red or an existing contract requires it. Avoid contrivances to keep future tests failing. If an existing Skip or out-of-scope test datum would need modification, report why before editing. Leave future Skips unread for the purpose of predicting whether they pass.

Skip an exhaustive upfront impact analysis. After editing, rerun Red's test with the same input and run the default regression tests specified in the shared stage rules. Investigate any failures.

Keep expectations and external contracts intact. Never make Green by deleting, skipping or excluding a test. Stop for an indispensable undecided contract. Return suspected test errors without unilateral repair. If a specification change breaks another test, distinguish an old contractual expectation from a regression against the confirmed contract. Fix and retest regressions caused by this change in this Green. Record any independent violation of another confirmed contract under the shared rules, finish this Green, and return it to the coordinator.

If you think of a separate example for a confirmed contract with no test or verified failure on the target, send the smallest example, basis for the expected result, reason and activation condition to the coordinator. The test writer registers the Skip.

## Reusing code

For copied, moved or shared code, examine each condition or operation newly reached at the destination. Check whether the current test requires it or it follows naturally from the requirement. Passing tests at the original site do not establish necessity at the new one.

If a new type must declare out-of-scope members to satisfy an interface, use only declarations and the minimal unimplemented stubs needed to compile. In C#, use `throw new NotImplementedException()`. Defer implementation, including delegation, until the corresponding Red. Never redirect existing contract behavior to a stub.

## Handoff

Briefly flag potential needs and unverified behavior with reasons. Avoid expanding the candidate list, premature design or defending excessive implementation.

Return the uncommitted diff, final results, and justification for added or changed decisions and main operations. If you tested omission/substitution, identify the change, test, observation and what was retained. Revisit items Green check found unnecessary or unsupported within this Red. Stop on handoff. The coordinator decides when to bring the work to human review.

If the coordinator returns the case, supply the missing observations and corrections for the same Red, then return the updated diff and final results.
