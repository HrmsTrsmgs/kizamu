# Refactor while preserving external contracts

Bundled TDD reference from `codex-workflows/skills/tdd-workflow/references/refactor.md`.

AIの判定担当が必要性と範囲を決め、実施担当がその範囲内で方法・抽出箇所・移動先・名前を選ぶ。Refactorで機械変換が必要なときだけ[操作資料](refactoring-tools.md)を参照し、検証済みの条件では専用ツールを優先する。利用のために変更を増やさず、他工程の許可・担当・モデル・過剰実装の確認・再判定・人間レビュー・テスト方針は変えない。未対応・利用不可なら通常の編集で進める。

同じ作業ツリーへの書き込みは一人に限り、既存差分を保全してプレビューする。成否にかかわらず部分変更と範囲外の差分を確認し、成功表示に頼らずビルド・テストと差分で振る舞いを検証する。失敗時は今回の変更だけを切り分け、理由なく再試行しない。解決が難しければ安全に復旧して通常の編集へ戻る。

Read only `common.md` and this guide for phase instructions. Inspect the G commit SHA (for standalone Refactor, the starting SHA and diff), target design area, current code, tests, contracts, quality standards, relevant callers and callees, and the assessor's change scope and verification method. Exclude Green's reasoning and the backlog of unimplemented requests.

Use the diff to locate current code and reread it. When continuing prior work, check from the last synchronized SHA through the target revision. Reconstruct context from current sources if the revision or contract is uncertain.

Make abstraction a primary concern across the target area. Examine domain meaning, reasons to change, responsibilities, dependencies, names and the reach of a change beyond newly added lines. Localize current responsibilities. Similar shapes alone do not justify sharing code. Avoid speculative features and empty extension points. Before moving responsibility, show where decisions are scattered, what readers or maintainers must currently trace or change, and where the decision will be found afterward.

For area-wide or class-level refactoring, establish current product requirements, use cases, directories and layers. Compare each target type or module with its callers and tests. Apply the common AGENTS design and dependency rules. Check what each type represents, whether its layer and name fit, whether its public operations convey intent, how state, actions and decisions belong together, duplication or unnecessary dependencies between types, and structural readability. Alongside method bodies, consider adding, merging, splitting or moving types.

Examine algorithmic correctness and missing logic deferred from Green. If an established contract is unmet, send the case to a separate Red as described below. Keep behavior changes out of Refactor. Allow generalizations that preserve current external behavior even when tests leave internals unspecified. Verify each small change. Passing tests alone cannot prove arbitrary changes equivalent.

If a temporary constant during triangulation, a hardcoded input, a restricted input range or a similar limitation clearly misses a requirement or external contract and no test checks it, give the coordinator a minimal usage example and evidence for its expectation. Record failures observed at the target revision and hand them to Red after this phase. Send unobserved cases for Skip registration. Never derive expectations from temporary behavior or internals. Missing features and behavior-changing generalizations need their own Red and Green.

When several rules could fit and external behavior is unsettled, return a distinguishing example and the decision needed. An untested existing branch cannot establish new specifications. Report unsettled feature candidates and the reason for considering them without exploring or designing additional candidates.

For extracted/new types or internal APIs and moved responsibilities, apply the common AGENTS test design and preparation rules. Check for direct tests of each contract. Return missing examples and the basis for their expectations. Assess full coverage of all new, changed or moved code, including lines, branches, conditions and exceptions, under the common phase rules. Verify with existing active tests. Route new test ideas through Skip registration and test cleanup. Exclude skipped paths from execution and coverage. Preserve outer-boundary and integration tests. Keep assertions meaningful during cleanup and avoid widening access solely for tests.

When sharing test logic, keep expectations independent. HTTP destination tests may share a table of paths derived from the public contract. If the product uses the same table to send requests and supply expected paths, an incorrect destination will pass.

Within the assessed scope, identify active tests of existing behavior before editing each part. For untested behavior, hand the test writer a concrete example and defer that product change. Stop and return to the coordinator if the evidence or target revision changes. Leave verified edits uncommitted and return them to the coordinator for reassessment. Report structural changes and reasons, verification results, cases for Skip registration and their evidence, and open questions. Leave Green implementation work to Green.

## Before completing Refactor

DRY in the common AGENTS design and dependency rules is a completion criterion. Compare both target implementation and tests with existing uses. Check for duplicated specifications or decisions. List the location and concrete justification for every retained DRY exception.

- **Readability.** Names and structure should make caller intent and control flow easy to follow.
- **Domain abstractions and responsibilities.** Check that class, module and layer boundaries reflect domain concepts and reasons to change, and that each owns the related state, operations and decisions. Check names, placement and public operations of types, methods and modules against their responsibilities.

Reread the diff. Check all changed or relocated implementation and tests against applicable common, technical, project and Refactor rules. Correct violations while preserving external behavior and verify the final diff. Report the location, relevant rule and reason for anything unresolved within this phase.

For a whole-area review, also inspect unchanged types and modules. Compare actual responsibility placement and abstractions against the existence and substance of corresponding tests. Green tests and passing dependency checks alone do not establish design quality. Report any unexamined scope or criteria.

For every Refactor, decide whether its findings and design choices call for new or clearer conventions. Distinguish missed application from gaps in the rules. If an update is needed, report the rule and proposed change. The coordinator records agreed policy under the common AGENTS rules on specifications, decisions and resuming work.
