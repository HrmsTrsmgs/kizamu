# C# and .NET rules

## Project supplement

Use this section with the installed `csharp-conventions` skill. If the skill is unavailable, also use the bundled rules below.

- Use standard English identifiers that other developers can read in portfolio production code.
- For immutable record updates, parameter lists in type declarations, multiline assignments and calls, LINQ query line breaks and reference-identity comparisons, follow [style and naming](#style-and-naming) and [LINQ and types](#linq-types-and-null). Supplement an older installed skill with the relevant section.
- Remove null elements with `where value is not null` or `Where(value => value is not null)`. Reserve `OfType<T>()` for filtering by type.
- Run xUnit.net v3 on Microsoft.Testing.Platform v2 with `xunit.v3.mtp-v2` 4.0.2 and `coverlet.MTP` 10.1.1. Manage versions in `Directory.Packages.props`. See [build and verification](../../README.md#ビルドと検証) for `dotnet test` and coverage. Use an MTP-capable Test Explorer in Visual Studio.
- Pass `Xunit.TestContext.Current.CancellationToken` to cancellable async APIs. Import the read-only [TestCancellation](../../tests/TestSupport/TestCancellation.cs) property with `using static` inside the namespace after its file-scoped declaration, then use `CancellationToken` in test code. This avoids collisions with implicitly imported types. Reference `Kizamu.TestSupport` from the relevant projects and resolve the context at access time. Do not cache it in a constructor/static field, duplicate getters or add product parameters solely for tests.
- Prefer tuple collection expressions for multi-column v3 `TheoryData` where types and tested combinations are preserved. Keep concise single-column cases simple.
- Use `WebApplicationFactory` when an ASP.NET Core integration test needs the HTTP pipeline.
- Use the Apache-2.0 OSS fork AwesomeAssertions for .NET tests. Migrate existing FluentAssertions in a separate task from feature additions or adopting AI instructions.
- See [test names](../testing-style.md#test-names), [test setup and Moq](../testing-style.md), and [test organization](#test-organization) for the FakeTimeProvider rules governing clocks and timers.
- Verify the actual solution/project for each changed implementation. Use the skill's `references/verification.md` or [bundled verification](#verification) for nonincremental builds, SARIF and format checks.

## Bundled reference

These conventions come from Kizamu, the two AsData projects and Kotowari. Check the existing `.editorconfig`, language version, public contracts and consistent naming. Limit formatting changes to the requested scope.

See [test style](../testing-style.md#csharp-conventions) for tests, [rationale](#rationale) for the reasoning, and [verification](#verification) for code checks. During TDD design within the assigned stage.

## Green

For Green, read the implementation rules and prohibitions needed for this failure, including documentation and verification. Defer optimization and design improvements. During refactoring and assessment, including reassessment and skipped tests, apply all relevant conventions.

## Style and naming

- Omit facts already clear from inference or language rules. Be explicit when it clarifies intent or a boundary.
- Omit `private` on members private by default. Spell out other access levels.
- Default to unprefixed camelCase for private fields. Qualify a field with `this.` when a parameter or other name collides. Respect other consistent conventions already in use.
- Use target-typed `new` when the assignment, return or parameter type makes the constructed type clear and readability and overload resolution are preserved.
- To change selected values of an immutable record, prefer `with` when it preserves invariants and contracts. Avoid passing unchanged values back into the constructor.
- For `record`, `record struct`, class or struct primary constructors with attributed parameters or names/types too long for a clear line, break after `(`, indent one level, put each parameter and its attributes on one line, and place any base/interface list on the next line after the parameters. Short declarations may stay inline.
- Use `it` for lambda parameters with no distinctive meaning, `_` for unused parameters and discards, and `self` for extension receivers. Use `extension(T self)` when supported. Migrate existing syntax separately.
- Prefer expression bodies for short, readable value-returning methods, properties and indexers.
- Prefer collection expressions for arrays, collections or necessary materialization when supported and type and evaluation order are preserved. Consider `[.. source]` for arrays. Materialize only for a reason.
- Keep a ternary on one line only if its condition and both results read easily. Otherwise put `?` and `:` at line starts. Flatten a chain on the false side like `else if`: align `: nextCondition` and the final `: result` with the initial condition, and indent each `? result` one level.
- Keep a readable assignment on one line. For any multiline right-hand side, including calls, `await`, construction and queries, break after `=` and indent the whole expression one level.
- Keep a readable call or constructor on one line. For a multiline argument list, break after `(` and indent the arguments. Start a multiline argument (construction, collection, nested call or lambda) one level below its parent call, unless a lone initializer or short block lambda already makes nesting clear. Align object-initializer braces with the start of its construction expression. Apply the same indentation to calls in returns, expression-bodied members and lambdas. Avoid pass-through temporaries.
- Introduce a temporary for evaluation count, a conceptual boundary, reuse or a useful debugging observation. Meaningful names may explain an index, position or split result. An English name alone need not clarify Japanese specification language.
- Choose standard APIs and language features for their semantics as well as brevity. Use conventional .NET public API names. Tests may use Japanese specification terms. Follow local rules for the language of production code.

## LINQ, types and null

- Prefer LINQ for filtering, mapping, conversion and aggregation. Use query syntax unless method syntax reads clearly better. Put each `from`, `where`, `let`, `select` or other clause on its own line. Respect project performance and compatibility decisions.
- Remove nulls with `where value is not null` or `Where(value => value is not null)`. Reserve `OfType<T>()` for filtering by type.
- Prepare values with `let`, `select`, tuples and anonymous types. Put side effects such as assignment or writing in `foreach`, outside `Select`. Avoid `Array.ForEach` and `List<T>.ForEach`.
- Preserve evaluation count, order and lazy execution. Avoid `ToArray`, `ToList` and temporary variables solely for a loop. Explain necessary materialization, such as before mutating the source.
- For a multiline expression after `in` in a loop or query, break after `in` and indent the expression.
- Use `Any` for existence, `Any` or an available `IsEmpty` for emptiness, and `All` for universal checks. Use `Single` for exactly one, `SingleOrDefault` when zero is normal and multiple results violate a precondition, and `First` variants when uniqueness is unnecessary. Choose for meaning, not as a means of throwing. Decide whether a standard API exception is public behavior when fixing that contract in tests.
- Mark a `dynamic` boundary with a temporary named for the target and access. Give the destination an explicit type when returning to known types. Consider `as` or explicit typed assignments when inline casts obscure intent. For value types or other cases where `as` is unavailable, use the minimum cast required.
- Use `!` only for an invariant whose reason readers can trace. For reference identity, use `==` when it means reference identity for that type. Use `ReferenceEquals` when identity must be distinguished from value equality.

## XML comments

- Add XML documentation to every declaration recognized by IntelliSense in production and test code, regardless of visibility or clarity of name. Document the behavior under test or the role of test classes, methods and helpers.
- For public members describe the caller-visible role, parameters, returns, exceptions and constraints. For internal and private members explain implementation intent, state, invariants, caching or lazy creation as relevant.
- Add information beyond the name or type. Avoid detail likely to go stale. Update comments with behavior and constraint changes.

## Test organization

- Use the existing framework and test class for the actual public type or responsibility. Length or anticipated growth alone does not warrant splitting a class.
- For helpers genuinely shared by several test projects, consider a test-only class library after checking usage and dependencies. Reference it only where needed, keep implementation-specific helpers local, and distinguish the library from executable test projects.
- Default to Japanese sentences naming behavior and expected result. Use polite Japanese for user-facing HTTP API or UI tests. Internal tests need no blanket honorifics. Confirm scope before changing an existing naming convention or language.
- Skip runtime type asserts for facts guaranteed statically. Use an explicit type in examples demonstrating the type itself.
- Test the wiring and equivalence of delegated behavior on representative paths. Test a caller's own mappings separately. Avoid repeating the delegate's full suite or using delegation to justify wholesale test deletion.
- To control current time, elapsed time or timers, pass Microsoft's `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`) as `TimeProvider`. Set the starting time for the test and progress it with `Advance`.
- Avoid needless dependence on run order, shared output, personal paths, culture or time. Isolate temporary files per test and remove them when feasible. Add cases for relevant behavior.
- Follow the project's adoption of AwesomeAssertions or FluentAssertions. This skill does not authorize adding or migrating either.

## Test style

See [CSharp conventions](../testing-style.md#csharp-conventions).

## Verification

Identify the actual solution/projects, `global.json`, SDK, frameworks, restore state and existing commands. Use paths from this project.

After code changes start with the target and related tests. At Green/Refactor completion and before committing, normally build and run all tests for each affected implementation. Narrow only when dependencies or execution paths explain why the remainder is unaffected, and report the reason. Time alone is insufficient. Run the checks if that costs less than arguing for exclusion.

Reuse verification from identical code, configuration and execution conditions for handoffs or diagnostic review. Documentation-only changes require only relevant checks.

### Style and analysis

Check even suggestion-level `.editorconfig` findings on new or changed code. Explain any exception needed for behavior, compatibility, performance or readability.

For end-of-stage and pre-commit code checks, normally run a nonincremental build and static analysis using the following options. Use a real target in place of `<target>` and check duration.

```text
dotnet build <target> --no-restore --no-incremental -p:UseSharedCompilation=false -p:EnforceCodeStyleInBuild=true -p:RunAnalyzersDuringBuild=true -p:ErrorLog=obj/ide-diagnostics.sarif
dotnet format <target> --no-restore --verify-no-changes --severity info
```

Restore first if needed and state why network access is necessary. Explain any option unsupported by the project's framework or build. Read suggestions in the generated SARIF as well as exit codes and warning counts. Keep diagnostics out of commits. Only claim equivalence with Visual Studio after matching analyzers, extensions, targets and unsaved editor state.

Separate findings on changed lines from existing findings. Fix or explain those on changed lines. For a user-reported VS finding, compare its diagnostic ID, file, line and message without assuming it concerns recent changes. Distinguish an out-of-scope finding from one you could not reproduce.

Preserve test intent even for analyzer fixes. If a change such as making a member static alters what is tested, consider the smallest justified suppression. Avoid meaningless operations just to silence a diagnostic.

## Rationale

These personal defaults originated in Kizamu. Respect other existing conventions.

### Omit default private access

Explicit modifiers communicate access at the declaration. Where C# already defaults to private, stating only departures from that default keeps the same information more compact. This corresponds to `.editorconfig`'s `omit_if_default`. Keep public API access clear.

### Field names without prefixes

`_camelCase` and `s_camelCase` distinguish fields and statics at use sites and avoid collisions. Unprefixed names avoid visual noise. Prefer names, declarations and types that make their relationship clear, and qualify collisions with `this.`.

These are personal choices within the C# language, distinct from access modifiers and `_` / `s_` prefixes used in Microsoft code styles. Use conventional .NET public names such as PascalCase.

Comparisons include Microsoft Learn code style and IDE0040 options such as `for_non_interface_members`. Visual Studio defaults, Framework Design Guidelines and Microsoft's codebases each have their own scope. When static status matters, the declaration and access through the type name can convey it.

### Temporaries and abstraction

An English intermediate name can add little, especially in tests read as Japanese specifications. Introduce a variable for a concept, evaluation count, reuse or a useful debugging boundary. Otherwise read the expression directly. Preserve readability when inlining.

Favor abstractions that localize current responsibilities and reasons for change. Distinguish organizing today's design from scaffolding speculative features.
