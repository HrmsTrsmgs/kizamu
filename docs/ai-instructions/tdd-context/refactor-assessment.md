# Assess refactoring: need and scope

Bundled TDD reference from `codex-workflows/skills/tdd-workflow/references/refactor-assessment.md`.

Read the shared stage rules and this file. Compare target revision, diff, relevant current code/tests and confirmed contracts. Review the shared worktree read-only. Decide if refactoring is needed. If so, return the location, concrete burden on readers or maintainers, scope, contracts to preserve and verification method.

Compare baseline and target first. Separate the diff from test preparation through Green from pre-existing work. During test writing, review every added/changed test and its setup after the body has been written. After Green, review every line added or changed since test preparation. In both cases read surrounding code and callers. For standalone Refactor, read the requested code line by line. Report reviewed files and ranges, lines needing changes and reasons. Group adjacent lines with the same reason. Identify any unread portion. On reassessment, check prior findings against the latest revision and inspect every line touched by cleanup. Even when earlier findings are gone, determine whether more remains.

- **Within test writing:** Check test names, placement, setup responsibilities, and whether the body reveals preconditions, operations and expectations. Review new Skip tests line by line on the same basis. Route questions on a new public contract's design through the coordinator to test writing. Keep contracts and assertions intact during cleanup.
- **After Green or in standalone Refactor:** Including existing callers, examine abstractions, responsibilities, naming, spread of changes, duplication and dependencies. Report missing confirmed contracts or concrete examples lacking a test and the basis of their expected results. Assess the need for cleanup separately from missing external specifications.
