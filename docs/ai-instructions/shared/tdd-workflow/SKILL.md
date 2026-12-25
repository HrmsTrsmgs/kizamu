---
name: tdd-workflow
description: Use Red, Green and Refactor for new behavior, specification changes and bug fixes. Delegate with isolated histories when available. Follow a project's designated TDD entry. Excludes workflow documentation edits and measurement-only requests. Start standalone behavior-preserving refactors at assessment.
---

# TDD entry point

Match workflow version `2026-12-22.1` to project requirements. Apply to product development. Exclude this skill's installation and editing.

Prepare one test case, assess it and complete any necessary cleanup within test writing. Red runs the final test.

- Before launch or reuse, the conversation owner checks the [coordinator settings](references/models.md#launch-the-tdd-coordinator). Launch or replace a dedicated coordinator without parent history. In Codex default to `gpt-6-luna` with fixed `medium` effort and include authorized Git operations and environment work in the delegation.
- The coordinator reads the [workflow](references/run.md) and [model policy](references/models.md) before stages. Exclude delegated workers' instructions and deliberations from coordinator context. When substituting, read current stage instructions.
- Assign only [shared rules](references/common.md) and the worker's own stage guide. Workers neither consult peers nor redelegate.

When possible delegate sequentially to dedicated workers without parent history. Pass only artifacts downstream. Separate read-only checks and assessments from editing. Role switches or file splits alone cannot isolate history.

Follow workflow rules for switches and continuing workers, model policy for fallback. Preserve human review, permissions, commit and push rules.
