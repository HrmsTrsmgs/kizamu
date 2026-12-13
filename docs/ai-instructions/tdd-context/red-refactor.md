# Refactor the test

This is a substage of test writing. Read the shared stage rules and this file. Receive the revision, test, input, expected result, observation criteria and the assessor's scope. Use the project entry point to read the relevant common, technology-specific and project-specific rules. Apply them when reorganizing only the test and its setup. Preserve the contract, inputs, operations, expected results, observation criteria, active/Skip state, production code and placeholder APIs.

After the change, verify compilation and test registration. Red runs the active case and checks its failure; registered Skips stay skipped. Return any separate concrete example found during cleanup, with its basis, to the coordinator. Send the resulting revision, diff, test location and ID, command and verification through the coordinator for reassessment.
