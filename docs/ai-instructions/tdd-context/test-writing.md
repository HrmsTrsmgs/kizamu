# Test writing

Read the common phase rules and this guide. Activate one example by writing a new unskipped test or unskipping a registered test. Reuse an active test that demonstrates the same failure. Count each independently passable or failable data case in a parameterized test as one example.

For new, reused, newly skipped and unskipped tests, the test writer defines observation criteria that distinguish compliance with the contract from a violation. Specify which operation’s result to check, when and against what expectation. Give the coordinator these criteria with the test.

When selecting a case or ordering Skips, check existing tests for the behavior the example assumes. Normally test an unverified, independently observable prerequisite directly first. For example, verify a business rejection before mapping it to an HTTP response. Routing or authentication alone needs no such prerequisite. If a prescribed order or existing Skip sequence misses a prerequisite, report the gap and the required case to the coordinator before activation. Do not skip ahead or renumber unilaterally.

## Write a test

Design responsibilities, calls, inputs, return values and observable state changes from the caller's perspective, using the request and established contracts. Do not derive the API from an internal algorithm or implementation convenience.

Search for tests and API usage examples for the feature, domain, public boundary, similar use cases, callers and compatibility requirements. Read selectively. Cite the evidence that distinguishes current contracts, compatibility requirements, past specifications and tests whose meaning remains uncertain.

Normally inspect API declarations and usage examples to satisfy the existing-code review required by AGENTS. Avoid implementation bodies and internal design documents. Reuse settled contracts and choose one example for the next behavior. Defer exhaustive test plans and plans for the finished implementation.

Write the real caller's call site in the test. Check that the call conveys intent, names use domain language, argument meanings and order are evident, and the call avoids unnecessary implementation steps or unwarranted differences from existing APIs. Compare alternatives only for a concrete problem.

Derive expectations from user requirements, public contracts or independently verified examples. Expectations copied from product output or the lookup table under test cannot reveal its errors. Several assertions may express one behavior. Separate independent requirements. After writing the test body, add a minimal stub such as `NotImplementedException` only if needed to compile the proposed public API.

In the cycle that switches contracts, activate one test with the new expectation. Preserve other expectations independently of implementation convenience. Never expose private members solely for direct inspection. Normally specify an explicit exception contract with a test first.

## Unskip one case

Follow project-specific selection rules. Otherwise ask the user which group to use and unskip only its lowest-numbered case. If the target remains ambiguous, report it and leave the tests unchanged. The agent may run an available unskip script. Verify the chosen case and diff, then return that one case to the coordinator.

## Test refactoring and handoff

During a staged specification change, keep examples of the old contract active until the switch and treat failures as regressions. An old example is redundant if another active test guarantees the same conditions and external result. Activate the new expectation in the switching cycle. Earlier tests of agreed new cases stay skipped, with the switch as their activation condition.

Verify compilation and active/skipped status. Enable only one new example. Give the coordinator its location, ID, input, command, expected result and necessary contract. Submit new or changed tests for assessment within this phase. Hand Red the final version after assessment, any necessary cleanup and reassessment.

## Register a skipped test

When a change idea arises, check the example against a settled contract and existing tests for duplication. Add a compilable skipped test with its rationale and activation condition. Return unagreed future behavior as a candidate. Keep newly registered cases skipped even when preparing another case to execute. For a registration-only request, activate zero cases.

Use the project's Skip format. In the absence of one, prefix the reason with the group and its number within the group. Skip each data item individually when introducing cases incrementally. If the test framework cannot express this, clarify how to implement it. Obtain authorization before changing dependencies.

Return the test location, ID, reason, activation condition, compilation result and skipped status to the coordinator. Apply the same assessment, necessary cleanup and reassessment as for active tests while keeping the case skipped. In its later RGR cycle, unskip that one case during preparation and execute it in Red.
