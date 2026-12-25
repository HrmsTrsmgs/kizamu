# Test writing

Read the shared stage rules and this guide. For new, reused, skipped or reactivated tests, define **which operation's result to check, when and against what expectation**. Send the test and these criteria to the coordinator. They must distinguish compliance from a contract breach.

For screen scenarios separate the result from the interaction. Select the owner and public boundary under project responsibility rules. First check whether public operations and state expose the same breach without rendering. Screen wording, existing test placement or a missing ViewModel or API alone cannot justify a UI boundary. If an owner is missing, design its contract, inputs and observable results, preferring an appropriate existing owner. Put business rules in Domain and follow technology-specific rules for UI state.

When state and UI connections coexist, test the inner contract first in an independent Red and Green. Retain representative UI checks for display, events, binding, focus and pointer reachability. Use a real browser when necessary. Do not delete existing UI tests wholesale. Map expectations, order and counts to retained checks and preserve test-change approval conditions. Distinguish unsettled specifications from an undesigned API.

Briefly return the specification, responsibility owner, public boundary and why rendering is needed for a UI test.

## Before registering multiple Skips

Question existing types and responsibilities. Consider domain concepts, dependency direction, data ownership and consistency boundaries. Compare confirmed requirements with existing tests for gaps, overlap and prerequisites. Propose activation order.

For new or changed designs spanning layers, send the coordinator each layer’s responsibilities, dependencies and test coverage, key types, public operations, ownership and consistency boundaries. Wait for human design approval before writing tests. Skip repeat approval for additions within an approved design. Keep the same writer for registration.

## Choose one example

1. Look beyond the diff. Check assumed behavior against related specs, tests and shared setup. Reuse settled contracts and defer exhaustive test and implementation plans.
2. When selecting cases or ordering Skips, normally test independently verifiable prerequisites first. Verify a business rejection before mapping it to HTTP. Routing or authentication alone needs no such check.
3. If prescribed or existing Skip order misses a prerequisite, report the gap and needed example before activation. Never skip ahead or renumber unilaterally.

Reuse an active test demonstrating the failure. Otherwise write one unskipped test or enable one registered Skip. Count independently verifiable parameterized inputs separately.

## Write a test

- **Find contracts.** Search tests and API examples for the feature, domain, public boundary, similar uses, callers and compatibility. Read selectively. Cite evidence distinguishing current contracts, compatibility, old specs and uncertain cases.

  Normally use declarations and examples for AGENTS review. Avoid implementation bodies and internal design documents.
- **Design for callers.** Derive responsibilities, calls, inputs, returns and observable state changes from the request and confirmed contracts. Avoid deriving APIs from algorithms or implementation convenience.
- **Show real usage.** Write the actual call. Check intent and domain names. Compare alternatives only for concrete problems such as unclear argument meaning or order, extra steps or unwarranted differences from existing APIs.
- **Derive expectations independently.** Use requirements, public contracts or verified examples. Product output or the table under test can mask errors. Multiple assertions may express one behavior. Separate independent requirements.

After writing the body, add minimal stubs such as `NotImplementedException` only if needed to compile the proposed public API. Never expose private members merely for inspection. Normally test explicit exception contracts first.

### Switching contracts in stages

Keep old expectations active until the switch. Failures are regressions. Omit duplicates only when another active test guarantees identical conditions and external results. Skip early examples of agreed new behavior until the switch.

Activate one new expectation in the switching cycle. Never weaken others to suit implementation.

## Unskip one case

Follow project rules. Otherwise ask the user for the group and enable only its lowest-numbered Skip. If ambiguous, report without editing. The agent may run an available unskip script. Check selection and diff and return the case to the coordinator.

For activation alone, check the existing body and expectations against the confirmed contract. Keep them unchanged. If the specification needs reconsideration or the test needs editing, stop before activation and tell the coordinator why. Preserve approval for test changes, independent assessment, Red and human review.

## Test refactoring and handoff

Check compilation and active/Skip status. Return location, ID, input, command, expected result and required contract. Submit new or changed tests for assessment within this stage. Hand Red the result after any required cleanup and reassessment.

## Register a skipped test

1. When a change arises, check the confirmed example for duplication. Return unagreed future behavior as a candidate.
2. Add a compilable Skip with reason and activation condition. Use project format or prefix the reason with group and number within it.
3. For incremental data cases, skip each individually. If unsupported, clarify how to proceed. Get approval before changing dependencies.
4. Keep registrations skipped even when preparing an active case. Activate none for registration alone. Apply the same assessment, necessary cleanup and reassessment as for active tests.
5. Return location, ID, reason, activation condition, compilation result and Skip status to the coordinator.

In a later RGR cycle, unskip that case during preparation and run it in Red.
