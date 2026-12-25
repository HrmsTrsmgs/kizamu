# Refactor while preserving external contracts

Read only `common.md` and this guide as stage instructions. The AI assessor decides need and scope. Within those bounds the implementer chooses methods, extraction sites, destinations and names.

## Before editing

1. Check G's SHA (starting SHA and diff for standalone Refactor), assigned scope and verification method. When resuming, check changes since the last synchronized SHA. Reconstruct uncertain revisions or contracts from current sources.
2. Use the diff to locate current code. Read only relevant code, tests, contracts, quality rules, callers and callees. Exclude Green's deliberations and unimplemented requests.
3. Change only areas with identified active tests of existing behavior. Otherwise give the test writer a concrete example and defer that production edit. If evidence or revision changes, stop and return to the coordinator.

## Assess the design in scope

Judge abstractions by meaning, rationale, responsibilities, dependencies, names and impact. Stay in scope. Localize current responsibilities. Avoid sharing based on shape alone, speculative features and empty extension points.

Before moving responsibility, show where decisions are scattered, what readers or maintainers must trace or change and where to find the decision afterward.

For whole-area or class refactoring, establish current product requirements, use cases, directories and layers. Compare types and modules with callers and tests under common AGENTS design and dependency rules.

- Do names and layers fit what types represent? Do public operations convey intent?
- Are related state, actions and decisions together? Check duplication and unnecessary dependencies between types.
- Is the structure readable? Alongside method bodies consider adding, merging, splitting or moving types.

Always examine algorithmic correctness and missing logic deferred from Green. Allow behavior-preserving generalizations even when tests leave internals unspecified. Verify each small edit. Passing tests alone cannot prove arbitrary changes equivalent.

## When a gap has no confirming test

If a triangulation constant, hardcoded input, limited range or similar restriction clearly misses an existing requirement or contract without a confirming test, send the coordinator a minimal example and independent basis for its expectation.

Never derive expectations from interim behavior or internals.

- Record failures observed on this revision for a separate Red after this stage. Route unobserved cases to Skip registration.
- For competing rules with unsettled external behavior, return a distinguishing example and required decision. Untested branches alone cannot define new specifications.
- Report undecided additions and reasons without investigating or designing further candidates.

Send missing features and behavior-changing generalizations to their own Red and Green. Keep Green implementation out of Refactor.

## Mechanical edits

Consult the [tool reference](refactoring-tools.md) only when needed. Prefer verified tools within tested limits, editing directly if unavailable or unsupported.

Never expand scope for tools. Preserve other stages' permissions, assignments, models, excess checks, reassessment, human review and test policy.

- Use one writer per worktree. Preserve existing changes and preview edits.
- Regardless of reported success, inspect partial and unrelated changes. Verify behavior by diff, build and tests.
- On failure isolate this operation's edits. Retry only with cause. If recovery is difficult, safely undo only those edits and continue manually.

## Tests and verification

- Under common AGENTS test design rules, check direct contract tests for extracted or new types, internal APIs and moved responsibilities. Return missing examples with evidence for their expectations.
- Verify all new, changed or moved code with existing active tests. Assess full line, branch, condition and exception coverage under shared stage rules.
- Send new examples for Skip registration and test cleanup. Exclude skipped paths from execution and coverage.
- Retain outer-boundary and integration tests. Never weaken verification or widen access solely for tests.
- Keep shared expectations independent. HTTP destination tests can share paths derived from the public contract. Reusing the product's routing table masks incorrect destinations.

## Before completing Refactor

Reread the diff. Check changed or moved implementation and tests against common, technology, project and Refactor rules.

- **DRY is required.** Apply common AGENTS design and dependency rules. Compare implementation and tests separately with existing uses. Eliminate duplicated specifications or decisions and report locations and concrete reasons for exceptions.
- **Readability.** Verify names and structure reveal caller intent and control flow.
- **Abstractions and responsibilities.** Match class, module and layer boundaries to domain concepts and reasons to change. Group related state, operations and decisions. Check names, placement and public operations of types, methods and modules against their responsibilities.
- **Full review.** Include unchanged types and modules. Compare actual responsibility placement and abstractions with the presence and content of corresponding tests. Passing tests or dependency checks alone cannot establish design quality. Report unexamined areas or aspects.

Correct violations while preserving behavior. Verify edits and required results. For unresolved issues report location, rule and reason.

Each time, decide whether findings and design choices warrant new or clearer guidance. Distinguish missed applications from missing rules. Report needed rule changes. The lead applies agreed policy under common AGENTS guidance on specifications, decisions and resuming work.

Leave verified changes uncommitted and send them through the coordinator for reassessment. Return structural changes and reasons, results, Skip examples and supporting evidence, and open questions.
