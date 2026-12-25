# Coordinate the TDD cycle

## Responsibilities

**Conversation owner** — Handle user dialogue, requirements, goals, decisions, progress, human review and approvals.

1. Launch a dedicated [TDD coordinator](models.md). Send goal, contracts and reasons, open issues, tree, revision, existing changes, project instructions, stops and approvals together. Omit discussion history.
2. Send only changes on follow-up. You may [replace the coordinator](models.md#switch-the-coordinator) before compaction when changing features, correcting stale assumptions or handing off briefly between phases. Never direct phase workers yourself. In Codex route related work through the coordinator too.

**Coordinator** — Assign phase workers directly per the phase table. Pass artifacts one way.

- In Codex assign authorized Git, GitHub and Project operations to routine workers. Assign setup, technical investigation and incidents to general workers handling judgment calls (default Terra medium).
- Coordinate verification and rework. Workers await their own command results and retry only if safe, authorized and no stop applies. Verify the outcome before repeating an operation with side effects.

- Match revision, diff, verdict, evidence and measurements before handoff. Return gaps or conflicts to their owner without repeating specialist judgments.
- Pause affected work for decisions or approval. Return supporting material, diff and verification to the conversation owner, who handles all user questions and reports. On receiving the decision and authorization scope, verify the revision before resuming.

### From approval to the next phase

For “コミットして次へ” in Codex, use the same tree in this order.

1. The conversation owner checks the user’s explicit diff approval and next scope, then passes both to the coordinator, resuming it if needed. The coordinator pauses all edits and sends the revision, diff and checks to the routine general worker.
2. The general worker verifies tree, branch, HEAD, staged, unstaged and untracked changes. Stop on mismatch. Commit only the approved diff. Batch authorized Project updates and next-task data collection. Return the new HEAD, remaining changes and results to the coordinator. Push needs separate instructions.
3. Verify the returned HEAD and results. Continue within scope. On mismatch or failure stop and notify the conversation owner.

If general delegation fails, explain why. The coordinator substitutes at current settings. For coordinator launch failure follow the [model policy](models.md). Preserve permissions and stops.

### Final reply

After any coordinator request this turn, end the final user reply with “TDD担当　モデルID（推論レベル）”. Include initial work, follow-ups, research and checks, even on failure, interruption or pending approval.

- List all coordinators used in order. Mark settings unverified from launch or run data 未確認. Never substitute requested settings.
- For launch failure report 未起動 and why. For substitution report who acted and the actual settings.

## Start and establish context

### Baseline

1. Check request, location, branch, HEAD, staged and uncommitted changes, current phase and standard verification. The coordinator reads designated resume records and shares only necessary confirmed facts.
2. Locate the [usage log](usage.md) at start. Have one writer append one row after each phase and subphase, including reassessments and reruns after returns.
3. For pending Green changes from last time, compare the current diff with prior checks before deciding readiness for human review.

**Behavior-preserving refactor only** — Start with post-Green assessment. Without a G commit, use initial HEAD and distinguish existing changes from requested scope. Skip artificial Red, Green and G commits. Retain human review and commit approval.

For multi-responsibility work, prefer business and communication contracts before state and UI integration. Preserve user-visible outcomes and small Red/Green units. Adapt order to project and purpose.

### Launch and reuse

Before each phase, check [policy](models.md) for delegation, assignment and substitution. Use an actual tool without parent history. If launch fails, the coordinator substitutes per policy. Shared context is not isolated history. Creating a user-owned chat is separate from internal delegation.

Use one worktree sequentially. Confirm location after launch. Avoid rebuilding trees just for isolation. No parallel worker edits, subdelegation, cross-worker consultation or cross-phase roles.

| Phase | Reuse |
| --- | --- |
| Test design, writing and Skip registration | Continue with the same writer from design through registration. Reuse specs, tests and setup across cycles, check new prerequisites and switch for a new area |
| Activate an existing Skip | Match the role table. Stop and return specification review or edits to the writer |
| Red | Continue in one verification environment. Match the final case and observation criteria every time |
| Green | Fresh worker for each new Red. Return fixes and rework for that Red to its worker. Keep Green check independent |
| Assessment and refactoring | Continue separately by design area. Assessor must differ from the last editor and implementer. Reuse for reassessment if possible. A replacement reviews original scope and all refactored lines |

While synchronized revision and scope remain traceable, send only changes, new decisions and the next case. Reuse worker results. Check only gaps, contradictions and changes. Rebuild from current artifacts if contract or revision is unclear, worker unavailable or settings incompatible.

### Waiting and reporting

- When idle, await direct workers' notifications. In Codex use `wait_agent` with `timeout_ms: 3600000` (up to 60 minutes). Respect project overrides and imminent reporting deadlines.
- In Codex use `send_message` for active workers and `followup_task` after completion. Wait again on timeout alone. Investigate signs of stalls or missed messages. Use completion signals or realistic waits for both long commands and their outer tools. Avoid one-second polling.
- Omit start, receipt, wait and routine phase notices. Batch results, evidence, rework, recovery and remaining work at review or completion. Immediately escalate decisions, approvals, stops, serious anomalies and unresolved failures. Keep required reports (including intended Red failures) and important updates.
- The conversation owner awaits notifications and checks diffs and evidence for decisions and review. Reuse verified Git history, diffs and results. Check only gaps, conflicts or changes. Avoid polling and routine post-commit checks.
- Combine usage recording, model checks and Git state at phase end. Reuse matching results. Recheck what edits or concurrent work may invalidate. Track the coordinator’s and each worker’s latest logged input separately from the conversation when available. At 100,000 tokens or more, consider rotation at a brief handoff if work continues. Never rotate on count alone.

## Normal cycle

**Activate one new concrete case per cycle**, including coordinator substitution. Follow [common rules](common.md) for regressions. Cases after a fail-fast stop remain unrun.

### User limits

| Request | Stop after reporting |
| --- | --- |
| `Redまで` | Observed result from running the single final test |
| `Greenまで` | Green implementation, excess-code check, fixes and rechecks for any findings |

Neither authorizes commits or later phases. Never create empty commits. Finish without a further request.

### 1. Prepare the test

1. [Write one test](test-writing.md) or enable one Skip. If a prerequisite needs earlier verification, reconsider selection within existing instructions.
2. To change an agreed order or activation group, explain why, identify the earlier case and confirm with the user.
3. The worker writing or activating the case specifies the operation, observation and expectation, specification owner, public boundary and why rendering is needed. A supplied Skip or file does not settle the boundary.
4. Include refactoring assessment, necessary cleanup and [reassessment](#reassess-refactoring) within test writing. A separate assessor checks test validity and observation criteria.
5. Reuse verified cleanup results for unchanged tests and criteria. Give Red the final subphase output.

### 2. Verify Red

[Red](red.md) runs the final case against its observation criteria. Insufficient evidence blocks both success and Green.

| Outcome | Action |
| --- | --- |
| Execution prerequisites missing | Resolve and rerun |
| Unclear whether result tests the contract | Return final test, criteria and run record to the test-phase assessor for reevaluation before branching |
| Test, assumptions or expectations need revision | Return to writer. Repeat Red on the final cleaned test |
| Intended pass before implementation | Follow the [test-only procedure](#when-the-test-passes-before-green) |
| Intended failure | Immediately report test, input, expectation and actual failure in chat |

### 3. Resolve the failure

**Before launching Green**, verify the sole newly active case completed assessment, necessary cleanup and reassessment, then failed as intended on that final revision before production changes. Return multiple activations to preparation for narrowing. Pass only the qualifying case. Preserve pre-Green edits and new files via diffs or temporary copies.

1. Report production changes and the result of rerunning the test that failed in Red. Report overall regression results separately.
2. The independent [Green checker](green-check.md) reverts and tests each operation separately. [Return findings](#return-findings-from-the-green-check).
3. Present the uncommitted diff for human review. Make the G commit only after approval.

### 4. Assess cleanup

1. Skip implementation if no improvement is needed. Otherwise a separate worker refactors. Repeat [reassessment](#reassess-refactoring).
2. When clear, present any actual changes as an uncommitted diff. Obtain approval before the F commit, then proceed to the next Red.
3. Report results or the stopping point, including pending review.

Route further change ideas immediately to [test registration](#register-additional-tests). Implement in separate cycles. During assessment, report untested gaps to the coordinator separately from cleanup needs.

[Switch to a new Red](#switch-to-a-new-red) for an observed independent contract violation.

### Human review and approval

- Approval to commit a skipped test does not imply approval of its contents or expectations. When it is enabled, present the test body and expected results for the existing human review along with the activation diff.

- Match product changes to supporting active tests retained alongside them. After consolidation verify identical conditions, actions and expectations remain covered.
- Leave IDE-visible diffs. Present files, changes, checks and proposed message. No staging or committing before approval.
- After required assessments and checks, avoid identical reruns. Investigate concrete execution or environment failures and address human corrections as needed.
- Follow user instructions for pushes, PR creation and publishing. Apply common merge and runtime approval rules to integration PRs.

## Switch to a new Red

Return regressions from current edits to the responsible phase. For an independent confirmed contract violation observed on the target revision, follow these steps in any phase, including coordinator discoveries.

1. Record revision, diff, input, expected and actual results at discovery. Finish current work and verification, then give the coordinator both phase results and discovery record.
2. Report unrelated failures and verification they blocked. Never hide failing active tests behind Skip or commit with them failing.
3. After phase completion, choose one new failure for the next Red, starting with preparation. Record remaining failures for resumption.
4. Reuse an active test or write or enable one minimal case. Red verifies reproduction after necessary cleanup. If unreproducible, return conditions and actual results.
5. When resuming the original cycle, reconcile next phase, diff and verification again.

## Reassess refactoring

Repeat during test writing, after Green and for standalone Refactor.

1. On every return of changes and checks, the coordinator sends the latest revision to an independent assessor.
2. Check prior findings and further needs within [reassessment scope](refactor-assessment.md). Finish only on a revision confirmed clear.
3. If needed, send the implementer that revision, rationale and scope. Verify each iteration before reassessing.

| Scope | After each edit |
| --- | --- |
| Test cleanup | Check compilation and active/Skip status. Red runs the final case for intended failure |
| Post-Green or standalone | Verify existing behavior |

If required edits cannot be applied, findings repeat without progress or behavior preservation is uncertain, return reasons and stopping point. Unresolved findings block clearance, advancement and review.

## Return findings from the Green check

Match revision and evidence without repeating specialist judgments or experiments.

- **Missing evidence** — Withhold acceptance for unsupported operations or missing [restoration trials](green-check.md#evidence-per-decision). Return only the gaps to the checker. Use the role table for difficult technical judgments.
- **Implementation findings** — Return unnecessary or unsupported changes and regressions to the same Green worker for fixes and final tests. The checker rechecks edits and evidence.
- **Human review** — Resolve excess operations and evidence gaps. Require passing target and required regression tests on the final revision. The conversation owner matches the final diff to the findings and checks support for new independent operations. Hold review and return gaps to the coordinator. Do not repeat individual evidence checks or specialist judgments.

## Hand off only the required information

Give actual paths to this skill's `common.md` and phase document, plus project references.

| Owner | Input |
| --- | --- |
| [Test writing or activation](test-writing.md) | One behavior, use case, necessary confirmed contract, known compatibility constraints and API/test discovery points. Leave undecided APIs and final implementation open |
| [Skip registration](test-writing.md#register-a-skipped-test) | Untested case, expectation evidence and current activation ID if any. Keep additions skipped |
| Assessment (`refactor-assessment.md`) | Test or product side, baseline, preexisting changes, target revision, test-preparation or Green edits, protected contracts and related tests. Read-only |
| Test cleanup (`red-refactor.md`) | Written revision, test, inputs, expectations, observation criteria, assessed scope and verification |
| [Red](red.md) | Cleaned revision, one test location, ID, input, command, expectation, confirmed contract and observation criteria |
| [Green](green.md) | One confirmed Red on final cleaned test, revision, location, ID, command, input, expected and actual failure, existing contracts to preserve, tests needed to check them and standard regression command |
| Green check (`green-check.md`) | Baseline, cycle-start diff, materials to restore the pre-Green state, Red case, existing contracts, related active regressions, submitted Green diff, precheck evidence, gaps and verification |
| Refactor (`refactor.md`) | G SHA (standalone baseline SHA and diff instead), design area, code, tests, contracts, design and quality rules, assessed scope and verification. Last synchronized SHA if continuing |

Add observation criteria for test assessment. For reassessment add prior findings, cleanup diff and results. Standalone scope follows the request.

### Green request

> Keep the test unchanged. Make only production changes required for this failure. Mechanically compare tests and changes, remove excess work and verify the final revision with the target and standard regressions. Return the diff, evidence per operation, results and gaps, then stop.

- Keep later cases and other public boundaries out of Green even if agreed. Omit implementation ideas, future or rejected candidates, Red comparisons and Refactor plans.
- Exclude Green reasoning, defenses and unimplemented requirement lists from Refactor.
- Never pass lengthy reasoning summaries or compliance declarations between phases.

## When the test passes before Green

Match final criteria to Red's record. Return missing records to Red and verification defects to the writer.

For an intended pass with no product change, record `実装前に意図どおり成功・製品差分なし`. Skip Green and its check. Hold the case for joint review. **Honor explicit stops first.**

Within scope repeat writing or activation through Red one case at a time. Prior passes do not count toward the next activation.

| Situation | Next step |
| --- | --- |
| First case fails as intended | Normal Green |
| Intended failure after passes | Reversibly set aside only the failing addition or activation and related changes. Exclude them from review, verification and commits. Keep shared setup needed by passes and unrelated work |
| No cases remain | Review accumulated passes |

### Review passes together

1. Before Green or at exhaustion, plan one commit per pass in writing or activation order. Include shared setup with its first consumer.
2. Verify target and required regressions pass at each planned commit. Present each diff, verification and proposed message together in one human review.
3. After batch approval, commit individually in presented order.
4. Only after all passes are committed, restore any set-aside case. Reconfirm its intended failure on the updated baseline in Red before Green.

Disclose implementation-first order. Never retroactively claim Red from later tests. If an external contract decision is essential, present only that decision to the user. Do not invent requirements for the current Green. Use a new Red and Green for contract changes.

## Requests to register multiple Skips

Assign [overall design](test-writing.md#before-registering-multiple-skips) to the writer. For new or changed designs spanning layers, route the proposal through the conversation owner for human approval before test writing. Do not repeat approval for additions within a reviewed design. Design approval does not approve tests or activation.

## Register additional tests

Whenever a separate implementation or cleanup idea arises, identify behavior and corresponding tests immediately.

- For confirmed violations observed on the target revision, [switch to a new Red](#switch-to-a-new-red).
- If untested with no violation observed, check expectation evidence and duplication. Register a confirmed-contract case as Skip with reason and activation criteria.
- Register even if cleanup is unnecessary. Wait for test activation before changing production code for that idea.

### Ownership and verification

1. The writer registers discoveries during test writing. Other owners route discoveries through the coordinator to the writer.
2. Separate writer, assessor and cleanup worker. Assess, clean up as needed and reassess skipped bodies, setup and placement just like active tests.
3. Additions do not count as Red. Keep any selected Red as the only new active case. For registration alone activate none, verify compilation and Skip status and never claim expectations ran.
4. Return the cleaned diff to the originating cycle. Match verification to that revision before advancement or human review.

## Record gaps and candidates

- Report Skip location, ID, gap evidence, reason and activation criteria. Avoid duplicating them in docs.
- Confirm the activation group with the user, enable only its lowest-numbered Skip, and confirm intended Red on that case before Green in the next RGR.
- For untested open questions, check existing tests and records for duplicates before adding to project candidates or roadmap. Separate subject, reason, facts, proposals and unknowns. Obtain agreement before planning implementation.

Keep candidate lists out of Green, Refactor and current implementation. Follow common decision and handoff guidance for review waits, interruptions and reviewing and committing retained records.
