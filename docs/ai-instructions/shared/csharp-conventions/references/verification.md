# .NET builds, tests and IDE diagnostics

Identify the solution/projects, `global.json`, SDK, frameworks, restore state and existing commands. Use this project's paths.

Start with target and related tests after code changes. At Green/Refactor completion and before commits, normally build and run all tests for affected implementations.

Narrow only when dependencies or execution paths show the rest is unaffected. Report why. Duration alone never suffices. Run checks when cheaper than justifying omission.

Reuse verification under identical code, configuration and execution conditions for handoffs or diagnostic review. Documentation-only changes require only relevant checks.

## Style and analysis

Check even suggestion-level `.editorconfig` findings on new or changed code. Explain any exception needed for behavior, compatibility, performance or readability.

For end-of-stage and pre-commit code checks, normally run a nonincremental build and static analysis with these options. Replace `<target>` with a real path and check duration.

```text
dotnet build <target> --no-restore --no-incremental -p:UseSharedCompilation=false -p:EnforceCodeStyleInBuild=true -p:RunAnalyzersDuringBuild=true -p:ErrorLog=obj/ide-diagnostics.sarif
dotnet format <target> --no-restore --verify-no-changes --severity info
```

Restore first if needed and state the purpose of network access. Explain options unsupported by the project's framework or build.

Read SARIF suggestions alongside exit codes and warning counts. Keep diagnostics out of Git. Verify analyzers, extensions, targets and unsaved state before claiming Visual Studio equivalence.

Separate findings on changed lines from existing findings. Fix or explain those on changed lines.

For a user-reported VS finding, compare its diagnostic ID, file, line and message without assuming it concerns recent changes. Distinguish an out-of-scope finding from one you could not reproduce.

Preserve test intent even for analyzer fixes. If a change such as making a member static alters what is tested, consider the smallest justified suppression. Do not add meaningless operations to silence a diagnostic.
