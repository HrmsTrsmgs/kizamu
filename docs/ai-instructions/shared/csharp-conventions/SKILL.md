---
name: csharp-conventions
description: Apply personal C#/.NET conventions to code, XML docs, tests and static analysis when adding, changing or reviewing C#. Project conventions take precedence.
---

# C# and .NET conventions

Based on Kizamu, both AsData projects and Kotowari. Check `.editorconfig`, language version, public contracts and consistent naming. Limit formatting changes to the requested scope.

In TDD design only within your stage. Read by task.

| Task | Guidance |
| --- | --- |
| Writing, organizing, assessing or reassessing tests, including Skip registration | “Test organization” and [test style](references/testing-style.md) |
| Refactor assessment or execution | Relevant conventions |
| Explaining choices | [Rationale](references/style-rationale.md) |
| Checking code | [Verification](references/verification.md) |

## Green

Read only the conventions and prohibitions essential to this implementation in “Style and naming” and “LINQ, types and null”. Follow “XML comments” and verification requirements. Defer design improvements and optimization.

## Style and naming

- Omit what inference or language rules imply unless it clarifies intent or boundaries.
- Omit default `private` and specify other access levels.
- Default to unprefixed camelCase for private fields. Use `this.` for collisions with parameters or other names. Respect existing consistent alternatives.
- Use target-typed `new` when the assignment, return or parameter type makes the constructed type clear without harming readability or overload resolution.
- Use `with` for partial immutable record changes when it preserves invariants and contracts. Avoid copying unchanged arguments.
- Short, readable `record`, `record struct`, class or struct primary constructors may stay inline. For attributed parameters or long names/types, break after `(` and indent one level. Use one line per parameter with its attributes. Put any base/interface list on the next line.
- Use `it` for lambda parameters with no distinctive meaning, `_` for unused parameters and discards, and `self` for extension receivers. Use `extension(T self)` when supported. Migrate existing syntax separately.
- Prefer expression bodies for short, readable value-returning methods, properties and indexers.
- Prefer collection expressions for arrays, collections and necessary materialization when supported and type and evaluation order are preserved. Consider `[.. source]` for arrays. Do not materialize just for the syntax.

### Wrapping and indentation

- Keep a ternary on one line only if the condition and both results read easily. Otherwise put `?` and `:` at line starts. Flatten false-side chains like `else if` by aligning `: nextCondition` and the final `: result` with the first condition. Indent each `? result` one level.
- Readable assignments may stay inline. For multiline expressions (calls, `await`, construction, queries, etc.), break after `=` and indent one level.
- Keep readable calls or constructors inline. For multiline argument lists break after `(` and indent one level.
- Start multiline arguments (construction, collections, nested calls, lambdas) one level below the parent call. A lone initializer or short block lambda with clear nesting needs no extra break. Align object initializer braces with the construction expression.
- Indent calls and arguments even in returns, expression bodies and lambdas. Avoid pass-through temporaries.

### Locals and terminology

- Use locals for evaluation count, concepts, reuse or useful debugging. Name meaningful indexes, positions or split results.
- An English name alone need not clarify Japanese specification language.
- Choose standard APIs and language features for their semantics as well as brevity. Use conventional .NET public API names. Tests may use Japanese specification terms. Follow local rules for the language of production code.

## Public library API design

For .NET public library API design decisions that project and shared rules leave open, use the relevant guidance in [Framework Design Guidelines, third edition (2020)](https://www.informit.com/store/framework-design-guidelines-conventions-idioms-and-9780135896464) as the default. When designing or reviewing new APIs, consult the sections needed for the decision, such as naming, types, members or exceptions.

If you cannot consult the third edition, you may use the [Microsoft Learn excerpts](https://learn.microsoft.com/dotnet/standard/design-guidelines/) as second-edition material. Do not assume the third edition gives the same guidance. Preserve existing public contracts unless there is an independent reason to change them.

## LINQ, types and null

- Prefer LINQ for filtering, mapping, conversion and aggregation. Use query syntax unless method syntax reads clearly better. Put each `from`, `where`, `let`, `select` or other clause on its own line. Respect project performance and compatibility decisions.
- Remove nulls with `where value is not null` or `Where(value => value is not null)`. Reserve `OfType<T>()` for filtering by type.
- Prepare values with `let`, `select`, tuples and anonymous types. Use `foreach` for assignments and writes. Keep side effects out of `Select`. Never use `Array.ForEach` or `List<T>.ForEach`.
- Preserve evaluation count, order and lazy execution. Avoid `ToArray`, `ToList` and temporaries solely for a loop. Explain necessary materialization, such as before mutating the source.
- For a multiline expression after `in` in a loop or query, break after `in` and indent the expression.

### Presence, count and position

- Use `Any` for existence, `Any` or an available `IsEmpty` for emptiness, and `All` for universal checks.
- In production and tests, prefer `First()`, `Last()` and `Single()` over indexing to express first, last and only element intent.
- When the contract returns a default for an empty sequence, use `FirstOrDefault()`, `LastOrDefault()` or `SingleOrDefault()`.
- Use the single-element variants when uniqueness matters. Even `SingleOrDefault()` throws on multiple elements. Choose for meaning, not as a means of throwing. Decide whether a standard API exception is public behavior when fixing that contract in tests.
- First and last variants cannot establish count. For two items keep the count assertion when comparing `First()` and `Last()`. Use indexes for positions, e.g. `[1]` for the second regardless of length. Avoid mechanical replacement for CA1826.

### Type boundaries and reference identity

- Mark a `dynamic` boundary with a temporary named for the target and access. Give the destination an explicit type when returning to known types.
- Consider `as` or explicit typed assignments when inline casts obscure intent. For value types or other cases where `as` is unavailable, use the minimum cast required.
- Use `!` only for an invariant whose reason readers can trace. For reference identity, use `==` when the type defines it that way. Otherwise use `ReferenceEquals` when identity must be distinguished from value equality.

## XML comments

- Add XML documentation to every declaration whose documentation IntelliSense recognizes in production and test code, regardless of visibility or name clarity. Include test classes, methods and helpers. Explain the behavior under test or the helper's role.
- Describe public members' caller-visible role, parameters, returns, exceptions and constraints. For internal and private members explain relevant implementation intent, state, invariants, caching or lazy creation.
- Add information beyond the name or type. Avoid detail likely to go stale. Update comments with behavior and constraint changes.

## Test organization

- Use the existing framework and test class for the public type or responsibility. Length or anticipated growth alone does not warrant splitting a class.
- For helpers genuinely shared by several test projects, consider a test-only class library after checking usage and dependencies.
- Reference the library only where needed, keep implementation-specific helpers local, and distinguish the library from executable test projects.
- Default to Japanese sentences naming behavior and expected result. Use polite Japanese for user-facing HTTP API or UI tests. Internal tests need no blanket honorifics. Confirm scope before changing an existing naming convention or language.

### What to verify and where

- Skip runtime type asserts for facts guaranteed statically. Use an explicit type in examples demonstrating the type itself.
- Test the wiring and equivalence of delegated behavior on representative paths. Test a caller's own mappings separately. Avoid repeating the delegate's full suite or using delegation to justify wholesale test deletion.
- To control time, elapsed time or timers, pass Microsoft's `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`) as `TimeProvider`. Set a suitable starting time and advance it with `Advance`.
- Avoid needless dependence on run order, shared output, personal paths, culture or time. Isolate temporary files per test and remove them when feasible. Add cases for relevant behavior.
- Follow the project's adoption of AwesomeAssertions or FluentAssertions. This skill does not authorize adding or migrating either.
