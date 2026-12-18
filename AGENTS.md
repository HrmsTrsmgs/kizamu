# Kizamu contributor instructions

Use the installed common instructions 2026-12-19.4 and TDD 2026-12-19.2 (codex-workflows b0b230f98b56f206126951a94d7c29e0eded407c) by component when available. Preserve project-specific rules and wait settings. For Codex, use Luna medium for routine general work and Terra medium for diagnosis and document/settings changes, subject to role-specific overrides. Specify the model and reasoning effort explicitly when launching or replacing a worker and verify the actual settings. Stop affected reuse or subsequent work on mismatch, preserve pending changes and approvals, and hand off at the correct settings. The TDD coordinator assigns phase workers using the applicable profile. The conversation owner keeps dialogue, decisions and approvals.


## Common guidance update (2026-12-19.4)

Check personal AGENTS and `tdd-workflow` separately. For each installed source matching its version (AGENTS `2026-12-19.4`, TDD `2026-12-19.2`) (`codex-workflows` commit `b0b230f98b56f206126951a94d7c29e0eded407c`), use it in preference to the older version specified below. Otherwise follow the existing selection procedure below.

With the updated TDD workflow, separate the conversation agent and TDD coordinator. For Codex, the updated model policy takes precedence over older assignment tables. Preserve explicit user choices, Claude Code project assignments, cross-implementation procedures, review and approval requirements.

For issue origins and searches including unclassified issues, apply the relevant rules from common guidance `2026-12-16.1` (`codex-workflows` commit `c0468083fb1aa416a41f91fe6d98e0233b987372`). If absent from the installed guidance, see [the bundled rules](docs/ai-instructions/common.md).

## Active common guidance

Use the [shared version selection](#select-the-shared-version) below.

## Which instructions to use

- Start with the [version selection](#active-common-guidance) and the [project rules](docs/ai-instructions/kizamu.md). Workers read only the sections needed for their assignments.
- Use the [TDD entry point](docs/ai-instructions/tdd.md) for new or changed behavior, bug fixes and behavior-preserving refactors. Operational documentation and measurement-only tasks do not start product TDD. Use the shared model policy to determine delegation and coordinator fallback. For Codex worker models, reasoning levels and handoffs, apply [Kizamu's model assignment and handoffs](docs/ai-instructions/tdd.md#model-assignment-and-handoffs).
- When waiting for delegated agents in Codex, follow [Waiting for subagents](docs/ai-instructions/tdd.md#waiting-for-subagents).
- For C#/.NET use `csharp-conventions` and the [project supplement](docs/ai-instructions/csharp.md#project-supplement). Read the bundled C# fallback only when needed.
- The lead follows [Project tracking](docs/ai-instructions/common.md#github-projects) for registration, progress, completion and PR links. Use [public contract design](docs/ai-instructions/common.md#design-and-dependencies), the [Green reuse check](docs/ai-instructions/tdd-context/green.md#reusing-code) and the [pre-completion Refactor rules](docs/ai-instructions/tdd-context/refactor.md#before-completing-refactor) for their respective decisions.
- For documentation-only work, follow [Git and worktrees](docs/ai-instructions/common.md#git-and-worktrees). For uncertain direction or high-cost assumptions, use [choosing a direction](docs/ai-instructions/common.md#choosing-a-direction).
- For a new worktree-bound Codex chat follow [the common worktree procedure](docs/ai-instructions/common.md#git-and-worktrees).
- Inspect type/module design and corresponding tests during full reviews and Refactor. Use [investigation and verification](docs/ai-instructions/common.md#investigation-and-verification), [changed-code coverage](docs/ai-instructions/common.md#changed-code-coverage) for every unit and the [shared stage rules](docs/ai-instructions/tdd-context/common.md).
- For TypeScript/React use `typescript-react-conventions` and the [project supplement](docs/ai-instructions/typescript-react.md#project-supplement). Without the skill use the bundled [code and tests](docs/ai-instructions/typescript-react.md#code-and-tests) and [React test boundaries](docs/ai-instructions/typescript-react.md#react-test-boundaries).
- In test changes/reviews match [Domain and UI test responsibilities](docs/ai-instructions/kizamu.md#domain-and-ui-test-responsibilities), the [project test style](docs/testing-style.md) and common test design rules. For shared processing, UI and state, compare responsibilities and contracts in [shared behavior](docs/ai-instructions/common.md#deciding-what-to-share) and [shared UI components and state](docs/ai-instructions/kizamu.md#shared-ui-components-and-state).

## Select the shared version

Check the installed personal AGENTS (`2026-12-04.4`) and `tdd-workflow` (`2026-12-16.3`) separately. Use each installed source when its declared version matches. For an absent, unknown or different version, complete that responsibility using the [bundled common rules](docs/ai-instructions/common.md) or [bundled TDD workflow](docs/ai-instructions/tdd-context/run.md). Public contributors need no access to the private upstream repository. TDD source: `codex-workflows` commit `5888d239df2b9ceaf36bd1bc8a2906e116f4baca`.

The previous published baseline, common AGENTS `2026-12-04.3` and TDD `2026-12-04.1`, came from `codex-workflows` commit `fa5afdf059d2ac74f0d17b7295334ab9f32dd745`. This bilingual revision incorporates subsequent uncommitted upstream changes. The fixed-filename rule was synchronized from `2026-12-03.4` (`ebfa4f1ce4a90e863210f459b7fd599325672eb4`), and test design/setup from `2026-12-03.3` (`43b33d6d32ef1a2f02487a0cbd8176b891809608`). Apply the bundled [fixed-filename rule](docs/ai-instructions/common.md#interpreting-requests) and [test design and setup](docs/ai-instructions/common.md#test-design-and-setup) even with installed common AGENTS.

The coordinator takes its workflow and model policy from the same source. Give a worker only that source's shared stage rules and its own phase guide. Do not rerun its entry point on resumption. Project requirements govern model selection, technology, product constraints, IDE and work tracking.

## Specifications and records

On start/resume the lead checks the chat and Project, follows the [record index](ai-notes/README.md) to relevant specifications, decisions and handoff details, and reconciles these with Git. Apply the common recording rules.

- Confirmed behavior and usage: relevant feature docs and tests. For decision reasons and rejected options see [technical decisions](docs/decisions.md).
- Tentative specifications: [development candidates](ai-notes/development-candidates.md), or Skip tests for concrete deferred behavior.
- Keep progress, verification and next actions in the chat and item status in GitHub Project. Put otherwise untraceable resumption details in the existing implementation plan or investigation. Give phase workers only the confirmed contracts needed.

## Maintaining instructions

Keep policy in the corresponding `*.ja.md` source and check matching English instructions and links when it changes. Translation-only fixes may update English while preserving the Japanese policy. Use only the English set during ordinary tasks.

Keep cross-project policies in the common AGENTS, technology skills and TDD guides in `codex-workflows`. Synchronize the public fallbacks. Keep product specifications, adopted packages, verification targets and record locations here. Do not promote temporary logs or unagreed proposals, or copy another project’s data, release procedure or implementation indiscriminately.
