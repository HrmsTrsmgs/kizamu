# Mechanical edits in Refactor

For Codex and Claude Code. Read only the relevant section. For other versions or layouts edit directly until both success and failure cases reproduce in isolation.

## Before and after

1. In a trusted project check path, branch, HEAD, staged, unstaged and untracked changes, original contents and destination existence.
2. Resolve paths at runtime. Check references, links and generated files. Avoid operations outside the tree or assignment, incomplete loads and concurrent writes. Keep sessions separate across trees.
3. Test overlapping edits in isolation with existing changes. Apply only the reviewed patch to the assigned tree. Reassess if inputs change between preview and application.
4. After applying, check untracked files, callers, unrelated namesakes, comments, formatting and existing changes. Separately check string references, reflection, interop and public names. Do not reproduce raw responses or local paths.

Multi-file rollback can fail. After errors or interruption compare with originals and undo only this operation. Report ambiguous edits without overwriting. Discard stale session results.

## C# — RoslynMcp.Cli 0.22.1

PowerShell 7 example. Select a solution with tests. Verify loaded projects and reference coverage. Opening only the library `.csproj` missed test references.

Tested with SDK 11, SDK-style .NET 10/11 and a two-project `.slnx` (also `.sln` on .NET 10). The tool uses Roslyn 5.0.0. Check SDK selection and support for newer syntax.

```powershell
$tool = Join-Path $HOME '.local/share/refactor-tools/roslyn-0.22.1/roslyn-cli.exe'
$edit = @((Resolve-Path ./Lab.slnx).Path, 'rename-symbol', '--source-file', (Resolve-Path ./Lib/Maths.cs).Path,
  '--symbol-name', 'Calc', '--new-name', 'Calculator', '--line', 8, '--column', 14, '--rename-file', 'false')
& $tool @edit --preview
```

- Positions are 1-based. Preview may list only files and summaries. Check targets before repeating without `--preview`. Check both exit status and JSON `success`.
- Prefer this tool for ASCII alphanumeric renames of classes, methods and locals. Avoid mass replacement.
- Use these only if evaluation count, access, placement and formatting can be checked. Consult only the selected operation’s `--help`.
  - `inline-method` for simple expressions and `extract-interface` or `extract-base-class` for a single member.
  - `move-type-to-file` for a new file and `rename-namespace` without moving folders.
- Edit directly for Japanese target names, method extraction including dedicated Arrange helpers, and signature changes. Preserve naming rules.

Tests rejected Japanese extraction names. Even an ASCII name lost multiple local outputs and failed compilation. CLI parameter reorder rejected arrays, and adding an optional parameter inserted explicit defaults at call sites.

## TypeScript

### PCs with 16 GB of physical RAM

Do not use the resident MCP. From the target worktree root, start the installed dedicated CLI only when needed. Edit directly if it is not installed.

```powershell
$tool = Join-Path $HOME '.local/share/refactor-tools/ts-1.1.1/ts-refactor.cjs'
$edit = @('rename', '--project', './app/tsconfig.json', '--project', './tests/tsconfig.json',
  '--file', './app/src/math.ts', '--line', '1', '--offset', '17', '--newName', 'twice')
$preview = (& node $tool @edit | ConvertFrom-Json)
if ($LASTEXITCODE -ne 0) { throw 'Preview failed' }
$preview.changes
```

Inspect all edits. Only if the scope and content match, run the following in the same shell.

```powershell
& node $tool @edit --apply $preview.token
if ($LASTEXITCODE -ne 0) { throw 'Apply failed' }
```

- Perform one operation at a time. Repeat `--project` for both the product and related tests. The CLI follows project references.
- The default preview returns `{ token, changes: [{file,line,offset,before,after}] }`. Check the exit status and changes, then add `--apply` and the token to the same arguments to revalidate and apply.
- Positions are 1-based. For `extractFunction`, `extractConstant` and `extractType`, specify `--file`, `--project`, `--startLine`, `--startOffset`, `--endLine` and `--endOffset`. The end is exclusive.
- Rename rejects shorthand properties. Edit public keys and unverified transformations directly. After extraction, replace temporary names and check scope and formatting.

### Other PCs — ts-mcp-server 1.1.1

Tested on Node.js 24 and TypeScript 6.0.3. Give MCP `ts-refactor` the actual `file` path resolved in the target tree. Check tsconfig and all references.

Inspect locations and edits with `preview: true`, then apply with the same inputs and `preview: false`.

- For function, variable or type `rename`, set 1-based declaration `line`, `offset` and `newName`. Check each preview location against the source and new name.
  Edit the entire rename directly for any shorthand property or external key. Renaming `{value}` to `{count}` changes the public key.
- For `extractFunction`, `extractConstant` and `extractType` use `startLine`, `startOffset`, exclusive `endLine`, `endOffset`. Replace temporary names with the chosen ones and check scope and formatting.
- Inline variables and move declarations or files directly. In tests, multiple uses repeated initialization and a failed move left imports changed.
