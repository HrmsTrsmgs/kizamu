# Test style

For test design, readability and preparation, follow common AGENTS or the [bundled rules](ai-instructions/common.md#test-design-and-setup).

## Readability

Compare libraries and syntax using real tests and preserve the observation. For instance, keep Domain layer, HTTP and JSON dependency restrictions in three separate tests. Test list order with one ordered expected list and the actual list. [Domain dependency tests](../tests/domains/dotnet/Kizamu.Domain.Tests/DomainDependenciesTests.cs)

## Test names

Name C# test methods and TypeScript cases in polite Japanese (です・ます調), including internal behavior. Give the condition, action and concrete observable outcome actually asserted. Distinguish the actor, subject and observer when they could be confused, e.g. 「別の利用者が記録の終了を要求しても所有者の一覧では終了時刻は未設定のままです」.

## Test setup and helpers

Move preparation unrelated to the specific behavior out of the test, even if only two lines. Keep differences from default conditions, the tested operation and its expected result visible. Follow common AGENTS for extracting, naming and placing Arrange helpers. Keep setup checks separate from assertions about the behavior. Moq verification may use helpers as described below.

Reuse setup for tests sharing the same assumptions. Create shared subjects/dependencies in the xUnit constructor or the relevant Vitest `describe` block's `beforeEach`. Extract unrelated case-specific setup per the common Arrange rules. For multiple values returned by case-specific setup, consider deconstructing a C# named tuple or TypeScript object after establishing shared defaults.

For example, shared setup can supply two recording tabs. A test for the stop target after a refresh should show which record the list response contains and the order of refresh and tab switching.

## Moq setup and verification

Normally put `Setup`, `SetupGet` and `Verify` in nearby, meaningfully named helpers so the test reads as precondition, operation and expectation. Name shared Arrange helpers for the state established. Name verification helpers so the subject is followed by the expected operation, e.g. `ShouldHaveReceivedUpdateRequest`. Pass expected call counts (`Times`), arguments, configured values and relevant deviations from defaults at the call site. Helpers may perform the assertion itself. Avoid unnecessary shared DSLs.

## Temporaries in setup

Inline a value passed only once to the next construction or call when clear. Use a temporary for reuse, evaluation order/count, async control, a meaningful observation or readability. Preserve evaluation timing and test meaning when inlining.

## Assert the subject directly

Apply the common direct-assertion rules to TypeScript using the Chai `should` exposed by Vitest. For example, compare the time point itself:

```ts
// Checks only the predicate result.
expect(record.startedAt.equals(開始時刻)).toBe(true)

// Direct comparison: subject, should, expectation.
record.startedAt.should.deep.equal(開始時刻)
```

If the structural assertion guarantees the runtime Domain class, use class instances in the expected array or parent object and compare with `should.toStrictEqual(...)`. `should.deep.equal(...)` accepts plain objects with the same properties. Strict equality also distinguishes undefined keys and sparse arrays. Check what each assertion guarantees before changing a time/duration comparison or JSON assertion.

Structural equality does not establish JavaScript `===` or object-key equality in `Map`. Verify identifier-based domain identity at the responsible operation with both matching and different IDs.

Enable `should` only in tests. Keep setup and type declarations in the [shared test initializer](../tests/should.mts) and load it in each test project. JSDOM DOM nodes have a separate prototype chain. Register the standard getter in the [React test initializer](../tests/frontends/typescript/react/test/setup.ts) too.

For nullable properties use a parent-object assertion such as `should.have.property(...)`. Use `should.not.exist(...)` when a UI query should find nothing. Avoid optional chaining that skips assertions and non-null assertions that hide the case. Compare the parent with `should.toStrictEqual(...)` to cover both a nullable value's contents and class. Type-check matcher combinations against the installed version. Follow common AGENTS for boolean subjects and changes that merely swap assertion syntax.

## JSON and time representations

Name a JSON contract explicitly. Assert directly on parsed keys, presence, nulls or values, and on the exact string where its spelling is contractual. Check the received time string, the instant it represents and the rendered HTML `datetime` string at their respective boundaries. When both instant and representation are guaranteed, make the observation clear from the name and expected value.

## CSharp conventions

Read this fallback only if you are not already using the installed C# test-style guide. Confirm the adopted libraries in the [project supplement](ai-instructions/csharp.md#project-supplement).

### When to name a value

Default to `var` for locals and exception-check lambdas. Use concrete types for fields, public signatures, lambdas without an inferable type, API examples demonstrating the type itself, or where inference seriously obscures intent. Select an appropriate delegate type when return or async semantics matter.

Use a temporary to share a repeated value or test subject, evaluate/enumerate or assert an exception once, name an independent concept, or inspect an intermediate result during debugging. Avoid generic `actual`, `result`, `value` or `expected` names that add nothing. Keep long expressions readable.

```csharp
tested.Value.Should().Be(expected);

var rows = tested.ToArray();
rows.Select(it => it.Id).Should().Equal(1, 2, 3);
rows.Select(it => it.Name).Should().Equal("a", "b", "c");
```

These examples illustrate style without assuming the specific types or APIs exist.

Prefer a name for the role. For the subject, use `tested` for a local/field if a different name would just repeat the type or be generic. Use `Tested` for a default subject held in a property. Preserve names for the comparison object, before/after states or dependencies. Avoid abstractions created solely for naming. Use Japanese identifiers when they clarify the specification.

### Setup and data

Prepare class-wide assumptions and subjects shared by many tests in the constructor using concretely typed readonly fields. Keep one-test values local by default. Follow the common AGENTS rules for test design and setup when extracting preparation. Avoid fields or constants introduced solely to share setup.

Inline short self-explanatory expected values. Name opaque samples such as long GUIDs or timestamps. Extract an expected value for reuse, excessive inline length, independent meaning or useful separate debugging.

### Fluent assertions

Verify the API in the adopted library and version. Normally keep `Should()` and its final assertion on one line so the English predicate reads as one phrase. Keep short properties, `Which` and `ToString()` together when clear. Wrap long expected values inside the arguments.

To check multiple exception properties, run the exception assertion once and keep the assertion result. Assert each property through `Which` directly.

```csharp
var action = () => tested.Execute();
var thrown = action.Should().Throw<ArgumentException>();
thrown.Which.ParamName.Should().Be("value");
thrown.Which.Message.Should().Contain("value");
```

Use `NotBeNull()` when a nullable value's non-nullness is part of the specification. After an assertion recognized by the installed version's nullability analysis, avoid `!`, `?? throw` or `Which` merely to reuse the value. Avoid extra asserts for compiler guarantees.

Preserve what is verified, test names, Skip state and reason, enumeration counts and evaluation timing when reorganizing. Judge whether the behavior under test is legible, independent of naming language or variable count.
