# Red: run the prepared case and verify its failure

Read the shared stage rules and this file. Receive the completed test-writing revision, including any necessary test refactoring.

**Check the diff immediately before execution.** If examples are newly active, only this one may be enabled. Later examples added to the suite must be Skips with reasons and enabling conditions. Report discrepancies before running the target.

Before changing the implementation, run the final test with the specified input. Compare the actual sequence of operations, results and whether the expectation was reached with the supplied observation criteria. Locate any failure and distinguish a missing API, a stub, the target behavior and environment or setup issues.

Return the revision, test location and ID, input, command, expected and observed results, failure location if any, and the comparison including operation order and supporting evidence. The coordinator sends only the one verified intended failure to Green. If the test exercises the target behavior and passes under the observation criteria, leave production code unchanged.

Never break working behavior to force a failure. Rerun once execution prerequisites are restored. Route clear test defects such as setup or doubles bypassing the operation or a weak expectation through the coordinator to test writing. If the criteria or validity of a pass or failure are unclear, send observations and questions through the coordinator to the test refactoring assessor for independent reassessment. Rerun the final version after revising the test or its assumptions.
