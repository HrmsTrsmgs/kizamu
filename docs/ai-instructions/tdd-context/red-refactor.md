# Refactor the test

Bundled TDD reference from `codex-workflows/skills/tdd-workflow/references/red-refactor.md`.

This is a substage of test writing. Read the shared stage rules and this file. Receive the revision after the test body was written, the test, input and expected result, and the assessor's scope. Reorganize only this test and its setup. Preserve the contract, operations, inputs, expectations, active/Skip state, production code and placeholder APIs.

After the change, verify compilation and test registration. Red runs the active case and checks its failure; registered Skips stay skipped. Return any separate concrete example found during cleanup, with its basis, to the coordinator. Send the resulting revision, diff, test location and ID, command and verification through the coordinator for reassessment.
