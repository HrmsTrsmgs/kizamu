# Assess refactoring needs and scope

Read the shared rules and this file. Keep the shared worktree read-only. Compare the target revision and diff with relevant current code, tests and confirmed contracts.

## Scope

Initially compare baseline and target, excluding pre-existing changes. Check every line in scope.

- During test writing, inspect changes to tests and setup.
- After Green, inspect changes from test preparation through Green.
- For standalone Refactor, inspect the requested scope.

Reassess prior findings, every subsequent change and affected areas on the latest revision. Check resolution and further needs. Skip verified unaffected areas. If the prior revision, reviewed scope or impact is unclear, recheck the original scope and every line changed by cleanup.

## Rules and readability

From the project entry point, identify applicable common, technology and project originals or bundled references. Read relevant sections.

Check each rule against all applicable code and each line against conditions and exceptions. Assess compliance separately from readability and maintainability. Violations always require correction.

## During test writing

For Skip activation and existing test reuse, independently inspect the existing body as well as Arrange, actions and expectations against project responsibility rules. Recheck the specification owner and public boundary. If rendering is unnecessary and only a UI test protects the inner specification, block Red and return it through the coordinator to test writing. Preserve UI-specific display, event connection and actual reachability guarantees. Passing tests or omission trials cannot establish the correct layer.

Include Skip registration and activation. Check naming, placement, setup responsibilities and visibility of preconditions, actions and expectations. Verify criteria detect contract breaches and setup and body meet them.

On referral from Red, independently reassess criteria and outcome validity against the final operation order, observations and contract. Give the coordinator the evidence.

Route concerns about new public contracts or verification through the coordinator to test writing. Preserve both during cleanup.

## After Green or in standalone Refactor

Check abstractions, responsibilities, names, change impact, duplication and dependencies including existing callers. Report missing confirmed contracts or untested examples with evidence for expectations. Distinguish cleanup needs from incomplete external specifications.

## Report to the coordinator

Always list reviewed files, ranges and sections, justified exceptions and unread areas. Identify lines needing improvement and violations with reasons. For required cleanup, specify location, burden on readers or maintainers, scope, contracts and verification.

Group adjacent lines sharing a reason. Assignments and reports need no copied rule text.
