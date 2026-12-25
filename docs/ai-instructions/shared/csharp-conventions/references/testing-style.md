# Test variables and fluent assertions

## When to name a value

Default to `var` for locals and exception-check lambdas. Use concrete types for fields, public signatures, lambdas without an inferable type, API examples demonstrating the type itself, or when `var` seriously obscures intent. Choose a delegate type conveying return or async semantics as needed.

Use a temporary to share a value or subject, evaluate/enumerate or assert an exception once, name an independent concept, or inspect an intermediate result while debugging. Avoid generic `actual`, `result`, `value` or `expected` names that add nothing. Keep long expressions readable.

```csharp
tested.Value.Should().Be(expected);

var rows = tested.ToArray();
rows.Select(it => it.Id).Should().Equal(1, 2, 3);
rows.Select(it => it.Name).Should().Equal("a", "b", "c");
```

These examples illustrate style without assuming the specific types or APIs exist.

Prefer a role name. Use `tested` for a local/field subject if another name would just repeat the type or be generic. Use `Tested` for a default subject held in a property.

Preserve names for the comparison object, before/after states or dependencies. Avoid abstractions created solely for naming. Use Japanese identifiers when they clarify the specification.

## Setup and data

Prepare class-wide assumptions and subjects shared by many tests in the constructor using concretely typed readonly fields. Keep one-test values local by default. Follow common AGENTS test setup rules when extracting preparation. Do not add fields or constants solely to share it.

Inline short self-explanatory expected values. Name opaque samples such as long GUIDs or timestamps. Extract expected values for reuse, excessive length, independent meaning or useful separate debugging.

## Fluent assertions

Check the adopted library and version for the API. Normally keep `Should()` and its final assertion on one line so the English predicate reads as one phrase. Keep short properties, `Which` and `ToString()` together when clear. Wrap long expected values inside arguments.

To check multiple exception properties, run the exception assertion once, keep its result and assert each property directly through `Which`.

```csharp
var action = () => tested.Execute();
var thrown = action.Should().Throw<ArgumentException>();
thrown.Which.ParamName.Should().Be("value");
thrown.Which.Message.Should().Contain("value");
```

Use `NotBeNull()` when a nullable value's non-nullness is part of the specification.

After an assertion recognized by the installed version's nullability analysis, avoid `!`, `?? throw` or `Which` merely to reuse the value. Avoid extra asserts for compiler guarantees.

Preserve what is verified, test names, Skip state and reason, enumeration counts and evaluation timing when reorganizing. Judge whether the behavior under test is legible, independent of naming language or variable count.
