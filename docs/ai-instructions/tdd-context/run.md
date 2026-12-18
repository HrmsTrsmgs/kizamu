# Coordinate the TDD cycle

## Current common policy (2026-12-19.4 / TDD 2026-12-19.2)

Apply this section before older instructions on the same topics. Preserve project-specific requirements.

After the human approves the reviewed diff and next task, halt coordinator edits. Assign authorized Git commit/push and routine environment or project checks to the general worker, then return the exact revision and results to the coordinator. Resume only within the approved scope. Record actual worker settings and usage at each stage, without duplicate subsidiary checks. Keep project wait settings.


The conversation agent manages user communication, goals, decisions, progress, human review and approvals. Launch a dedicated TDD coordinator under the [model policy](models.md) without parent history. Provide the objective, confirmed contracts, open questions, worktree, revision, existing diff, project guidance, stopping point and approved scope. Pass updates to the same coordinator until a [switch](models.md#switch-coordinators) is requested.

For every turn involving a request to the TDD coordinator, end the user-facing final reply with `TDD担当　モデルID（推論レベル）`. Include continuations, investigations, checks, failures, interruptions and approval waits. List all coordinators in order if switched. Report unverified launch details as 未確認 without inferring requested settings. Report a failed launch and reason, and identify any substitute and its actual settings.

The TDD coordinator chooses phase models and effort, launches workers directly and hands off artifacts one way. Route user reports and requests through the conversation agent. Pause affected work for decisions or approval, returning evidence, changes and verification. The conversation agent relays decisions and scope. The coordinator checks the revision before resuming. Avoid duplicate coordination or bypassing the coordinator.

When delegating, reconcile revision, diff, decision, evidence and observations before handoff. Return gaps and contradictions to the responsible worker without repeating their technical assessment. Identify the task's [token usage log](usage.md) at the start. Append a row after each phase or subphase, including reassessments and runs after handback.

## Start and establish context

Confirm the request, worktree, branch, HEAD, staged and other uncommitted changes, current phase and standard verification. The coordinator reads project resumption records and passes only the settled information each worker needs. If an unapproved diff came from the previous Green, compare the current diff against the previous checks before deciding whether to request human review.

For standalone behavior-preserving refactoring, start with the same assessment as after Green. Without a G commit, use the starting HEAD as baseline and distinguish existing uncommitted changes from the requested scope. Omit artificial Red, Green and G commits. Preserve human review and commit approval after changes.

Before each phase, consult the [model policy](models.md) for delegation, assignments and coordinator fallback. Where delegation is available, launch the worker with an actual tool and withhold parent conversation history. If launch is unavailable, follow the policy for the coordinator to run the phase. Running phases in the same context provides no history isolation. Creating a new user-owned chat is a separate operation from internal delegation.

Use the same worktree sequentially. Check each worker's worktree after launch. Avoid creating worktrees solely for isolation, parallel edits by phase workers, further delegation by workers, or consultations between them.

When delegating:

- A test writer may continue while designing the same external contract. Start a fresh Green worker for each Red cycle. Keep that worker for failed attempts on the same Red and corrections returned by the Green check.
- Keep each refactoring assessor separate from the immediately preceding author and the worker making the assessed improvements. Use a Green checker separate from Green.
- A Refactor worker may continue in the same design area if the last synchronized revision is identifiable. Never reuse a worker across phases. Rebuild context from current artifacts when revisions or contracts become unclear.

For a feature spanning responsibilities, prefer checking inner contracts and behavior, such as domain or communication, before connecting state and UI. Preserve user-visible outcomes and small Red/Green increments. The project's sequence or current goal may justify another order.

Follow the project's waiting policy. When completion notifications wake the coordinator, avoid short polling. A timeout alone does not warrant checking progress or Git again. Combine usage logging with Git status at phase completion. Reuse checks for the same revision and refresh anything that changes or concurrent work may have invalidated.

## Normal cycle

1. In [test writing](test-writing.md), write one case or activate one existing Skip. The writer specifies which action's result to check, when and against what (the observation criteria). Within this phase, assess the written test for refactoring, make necessary improvements, and [reassess](#reassess-refactoring). Assessment and implementation require different workers. The assessor validates both the criteria and the test. Reuse confirmed results for a cleaned test with unchanged content and criteria. Hand Red the final version. If the writer reports an unmet prerequisite, reconsider the case within existing instructions. Before changing the Skip group or agreed order, explain why and ask the user to confirm the proposed earlier case.
2. In [Red](red.md), run that one final case and compare observations with the criteria. Rerun after resolving setup problems. If the result's bearing on the contract is unclear, return the final version, criteria and execution record to the test refactoring assessor for reevaluation before routing. Insufficient evidence precludes both Green and accepting a pass. Pass only a case with an observed intended failure to Green. If the intended check already passes before implementation, follow the [test-only path](#when-the-test-passes-before-green). Return needed changes to tests, assumptions or expectations to the test writer and repeat Red on the final cleaned version.
3. Green implements. A separate worker [checks Green](green-check.md). The user reviews the uncommitted diff. Make the G commit after approval.
4. Assess refactoring after Green. Only if needed, have a separate worker refactor and repeat [reassessment](#reassess-refactoring). Once no improvement remains, have the user review any actual uncommitted changes. Make the F commit after approval, then proceed to the next Red.

Make only one concrete example newly executable per cycle. Before starting Green, verify the newly active case is the final test after assessment, necessary cleanup and reassessment, and that this exact version failed as intended before implementation. If multiple examples became active, return to preparation and select just one. Follow the [shared rules](common.md) for regression checks. If execution stops at the first failure, mark later cases unexecuted. The same gates apply when the coordinator runs the phases.

Once Red is confirmed, report the test, input, expected result and observed failure in chat. In Green, report the change and success for that same case, separately from overall regression results. For Refactor, report the outcome or stopping point, such as pending review. Route further change ideas to [test registration](#register-additional-tests) when found. Implement them in a separate cycle. If a separate confirmed contract violation independent of this change is observed, [switch to a new Red](#switch-to-a-new-red).

For a user limit of `Redまで`, run the one final test and stop after reporting the observed result. For `Greenまで`, implement Green, check for excess implementation, resolve findings, recheck and stop after reporting results. Neither limit authorizes a commit or later phase. If an assessment finds no improvement, omit the implementation worker. If it identifies a gap with no confirming test, return that finding separately from the refactoring decision and [register the test](#register-additional-tests). Never create empty commits. Finish when no further work was requested.

Before sending changes for human review, match the production diff to its active supporting tests and verify that those tests remain with the change. After reorganizing or consolidating tests, verify that active tests still cover the same conditions, action and expected result. At review, show target files, changes, verification and the proposed commit message. Keep the diff available in the user's IDE. Wait for approval before staging or committing. After the specified assessments and checks, reuse verification under unchanged conditions. Investigate concrete execution failures or environment problems and follow human revision requests as needed.

Push, create pull requests and publish as directed by the user. Follow the common merge and approval rules for integration PRs and execution-time approvals.

## Switch to a new Red

Return regressions to the phase that introduced them. If any phase reveals an independent violation of a settled contract on the target revision, record the revision, diff, input, expected and actual result at discovery. The same rule applies to findings observed by the coordinator. The discovering worker finishes its assigned work and verification, then returns its phase result and discovery record. After that phase, make the new case the next Red, beginning with test preparation. Report any remaining failures and what verification they prevented. For multiple new failures, select and confirm just one for Red. Record the rest for resumption. Never hide an active failing test by skipping it.

Reuse a matching active test, write one minimal test or unskip one. Red reproduces the failure after necessary test cleanup. If it cannot reproduce, return the conditions and actual result. Before returning to the original cycle, reconcile the next phase, diff and verification results. Do not commit a revision while existing active tests still fail.

## Reassess refactoring

After each cleanup in test writing, after Green, and in standalone Refactor, have the coordinator send the updated revision and verification to the independent assessor. On the latest revision, review the original scope and all areas the cleanup touched. Check resolution of prior findings and the need for further work.

If changes are needed, send the latest revision, evidence and scope to the implementer. Reassess after edits and verification. Repeat until assessment confirms no further improvement. For test cleanup, check compilation and active/skipped status after each edit. Red executes the final test to confirm the intended failure. After Green or in standalone Refactor, verify existing behavior after every refactoring pass.

If a required change cannot be made, a finding repeats without progress, or behavior preservation is uncertain, report evidence and the stopping point. Outstanding findings preclude declaring the work complete and proceeding to the next phase or review.

## Return findings from the Green check

Reconcile the target revision with the verification record. Match every term of each added or changed compound condition in the final diff to its omission record. Accept only when each row identifies the omission and tests run, with failing test IDs, inputs, expected and actual results or a concrete independent justification for retaining a term with no failures. Return skipped or blocked trials and incomplete records to the Green checker. Do not repeat the specialist assessment or experiments.

Return unnecessary changes, missing justifications and regressions caused by Green to the same Green worker. That worker corrects them and tests the final revision. The Green checker rechecks the changes and their justification. Request human review only after every new or changed decision and newly available independent operation is justified and the target and necessary regression tests pass on that revision.

## Hand off only the required information

Give each worker the actual paths to this directory's `common.md` and its own phase guide, plus the relevant project references.

| Worker | Handoff |
| --- | --- |
| [Write or unskip a test](test-writing.md) | One behavior and its use case, necessary settled contracts, known compatibility constraints, and references for finding existing APIs and tests. The coordinator leaves undecided APIs and the finished implementation open. |
| [Register a Skip](test-writing.md#register-a-skipped-test) | Example lacking a confirming test, basis for its expectation, and ID of the case selected for activation, if any. Keep newly registered cases skipped. |
| Test-writing or post-Green assessment (`refactor-assessment.md`) | Specify test or product side, baseline, pre-existing diff at cycle start, target revision, code added or changed in preparation or Green, contracts to preserve and relevant tests. Include observation criteria for test assessments. For reassessment, include previous findings, cleanup diff and verification. For standalone work, use the scope in the request. All assessments are read-only. |
| Refactor tests during test writing (`red-refactor.md`) | Target revision after writing the test body, test, input, expectation, observation criteria, assessor's change scope and verification method. |
| [Red](red.md) | Final cleaned revision, one test's location, ID, input, command, expectation, settled contract and verified observation criteria. |
| [Green](green.md) | One test with Red confirmed on the final revision after test refactoring (revision, location, identifier and command), input, expected result, observed failure, and the existing contracts and tests needed to preserve them. Include how to run the standard regression suite. |
| Green check (`green-check.md`) | Baseline and diff at cycle start, one Red case and existing contracts, submitted Green diff and verification results. |
| Refactor (`refactor.md`) | G SHA, or starting SHA and diff for standalone work, design scope, current code, tests and contracts, design and quality rules, assessor's change scope and verification method. For a continuing worker, include the last synchronized SHA. |

Assignment to the Green implementer

> Use the specified test unchanged. Change only the production code needed to resolve this failure. Stop when the target test and standard regression suite pass, and return the diff and execution results.

Withhold later examples and other public boundaries from Green, even if agreed. Omit implementation suggestions, future candidates, rejected options, Red's deliberations and Refactor plans. Withhold Green's reasoning, defenses and the unimplemented backlog from Refactor. Never relay long reasoning summaries or compliance declarations between phases.

## When the test passes before Green

Match the final observation criteria to Red's record. Return missing evidence to Red and inadequate test content to the test writer. For an intentional pass with no product change, record `実装前に意図どおり成功・製品差分なし`. Skip Green and its check and hold the case for joint review.

- Respect explicit stopping points. Consider the next in-scope case and repeat test writing (or unskipping) through Red one case at a time. Earlier passes do not count as newly activated in the next cycle.
- At the first intended failure, review any preceding passes together before Green. Temporarily set aside only the failing case's addition or unskip and associated changes so they can be restored. Exclude them from review, verification and commit. Preserve setup needed by passing cases and unrelated work. If the first case fails, proceed directly to Green as usual.
- Also review accumulated passes when no next case remains. Plan one commit per passing test in the order written or unskipped. Include shared setup with the first case that needs it. Verify the target tests and required regressions pass at each proposed commit. Present each case’s diff, results and proposed commit message together in a single human review. After approval of the batch, commit each case separately in the proposed order.
- After committing all passing cases, restore the deferred case. Have Red reconfirm its intended failure against the updated baseline before handing it to Green.

If implementation already preceded the test, state that order. Never report later test results as a past Red. If an undecided external contract is indispensable, present only that decision to the user. Leave new specifications to the user and handle a contract change in a new Red and Green.

## Register additional tests

At any phase, when another implementation or refactoring idea arises, identify the behavior and its test. If no corresponding test exists and no contract violation has been observed on this revision, confirm the expectation and absence of duplicate coverage. Register an example of the settled contract as skipped with its reason and activation condition. Make the product change only after activating its test. For an observed violation, [switch to a new Red](#switch-to-a-new-red).

The test writer registers cases found during test writing. Other workers send theirs through the coordinator to the test writer. Registered cases do not count as the cycle's Red. Register eligible examples even when no refactoring is needed.

For a new Skip's body, setup and placement, apply the same assessment, required test cleanup and reassessment as for active tests. Assign test addition, assessment and cleanup to separate workers. Keep only the already selected Red newly executable, if one exists. Registration alone activates zero cases. Check compilation and skipped status without claiming the skipped expectation ran. Return the cleaned diff to the originating cycle and verify that revision's results before the next phase or human review.

## Record gaps and candidates

Tell the user each added Skip's location, ID, evidence for the gap, reason and activation condition. Ask which group to activate and unskip its single lowest-numbered case. In the next RGR cycle, confirm the intended Red before Green. Avoid duplicating the same information in documents.

For untested items that warrant future consideration, check existing tests and records for duplication. Record the subject and reason in the existing project candidate list or roadmap, distinguishing confirmed facts, proposals and unknowns. A proposal becomes planned work only after agreement.

Keep the candidate list out of Green and Refactor and out of the current implementation scope. Follow the common AGENTS rules on specifications, decisions and resuming work for review or interruption handoffs and for reviewing and committing durable records.
