# Run one Red case and verify the failure

Read the shared rules and this file. Use the final test-writing revision after any cleanup. Check the case, surrounding specs and prerequisites needed to judge failure.

**Check the diff immediately before execution.** Only this case may be newly active. Later additions must be Skips with reasons and activation conditions. Return discrepancies to the coordinator before running.

Never break working behavior to force failure.

Run with the specified input before implementation. Compare actual operation order, results and expectations reached against the observation criteria. Locate failures and distinguish missing APIs, stubs, target behavior and environment or setup errors.

- **Intended failure.** The coordinator sends only this verified case to Green.
- **Pass exercising the behavior and meeting criteria.** Leave production unchanged.
- **Missing prerequisite.** Rerun after correction.
- **Clear defect**, such as setup or doubles bypassing the operation or a weak expectation. Route back to test writing through the coordinator.
- **Unclear criteria or outcome validity.** Send observations and questions through the coordinator to the test refactoring assessor for independent reassessment.

Rerun the final revision after revising tests or assumptions. Return revision, test location and ID, input, command, expected and actual results, failure site and comparison including operation order and evidence.
