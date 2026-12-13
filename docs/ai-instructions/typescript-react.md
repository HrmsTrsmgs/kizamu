# TypeScript and React rules

## Project supplement

Use this section with the installed `typescript-react-conventions` skill. If unavailable, also use the bundled reference below.

- Use Fastify for Node's business API and verify HTTP contracts with Vitest and Fastify `inject`. Target packages are `kizamu-backend-node` and `kizamu-backend-node-tests`. Include React and Node in root lint/test/build. Keep UI delivery and front-end API proxying outside the Node API.
- Default UI and user-facing text to Japanese. Use Vitest and React Testing Library. Follow [test names](../testing-style.md#test-names) and [React test boundaries](#react-test-boundaries) for state, hooks and `act`.
- Write assertions in subject → should → expectation order. Consult [subject assertions](../testing-style.md#assert-the-subject-directly) and [setup and helpers](../testing-style.md#test-setup-and-helpers). Preserve DOM/mock-specific observations and strict class restoration checks.
- Manage npm workspaces and the lockfile at the root. Normally run `npm ci`. After changes run focused tests, `npm run lint`, `npm test` and `npm run build`.
- Inherit common TypeScript settings from [tsconfig.base.json](../../tsconfig.base.json) and [tsconfig.node-next.json](../../tsconfig.node-next.json), plus [React's tsconfig.base.json](../../src/frontends/typescript/react/tsconfig.base.json) for React settings. Keep differences in ambient types, module systems, outputs and inputs in each configuration. Manage the Visual Studio JavaScript SDK version in [global.json](../../global.json) and npm-install suppression and Vitest launch settings in the root/tests Directory.Build.props.
- See [development environment and documentation](kizamu.md#development-environment-and-documentation) for Vite proxy, IDE startup and the responsibilities of UI delivery and business APIs. Distinguish CLI success from actual IDE verification.

## Bundled reference

These transferable conventions come from Kizamu. Check project decisions on display language, state management, packages and startup integration.

## Green

For Green, read the implementation rules and prohibitions needed for this failure, including documentation and verification. Defer optimization and design improvements. During refactoring and assessment, including reassessment and skipped tests, apply all relevant conventions.

## Code and tests

- Follow strict settings, existing lint rules and conventional English names. Keep uncertain state visible instead of silencing it with `any`, type assertions or non-null assertions.
- Trust static guarantees. Validate external inputs and values outside those guarantees at the receiving boundary. Match presence checks to the actual type: `!value` works for `object | undefined`. Compare explicitly to the absent value if `0`, `false` or an empty string can be valid.
- Represent fixed sets of states, operations and responses with literal types or unions. Preserve inference with `as const` when deriving types from fixed data. Give identifiers and free input their real contract types.
- Prefer `switch` when choosing one action by comparing one value against alternatives. Use a lookup table when the value-to-data/action mapping reads clearly as a list. Use `if` for independent conditions and guards.
- Keep business logic and transport details out of overloaded components. Introduce generic clients, state management, shared components or custom hooks only for an established need.
- Use existing transport boundaries and configuration for API URLs. Check project configuration for a Vite proxy or equivalent. In async `useEffect` work, account for effect lifetime, including updates after unmount.
- Use the existing test stack to verify user-visible output and actions. Follow project decisions on Vitest and React Testing Library. Applying these conventions does not itself justify new dependencies.
- Substitute the transport boundary in unit and component tests. Exercise actual external services only in explicitly scoped integration tests.
- Preserve design when testing internals such as state. Write Japanese test and data names that express the specification. Avoid unrelated, bulk renaming of existing conventions.
- Inline short self-explanatory values and name opaque samples such as GUIDs or long timestamps. Avoid empty `actual`/`result` aliases. Use `tested` when a subject needs a variable but a generic name would just repeat the type. For instance destructure `renderHook`'s public property as `{ result: tested }` when it holds the primary subject. Retain names for meaningful roles such as comparisons, before/after states and dependencies.
- For parameterized tests whose actions vary, keep the display name, action function, case-specific responses and expected values with each case. Invoke its action from the test body.
- Avoid dependencies on real-time waits, run order and personal environments. Verify requested failure displays and boundary states as well as successes. Confirm demo elements are absent when removal is required.

## Documentation comments

- In production and tests, add `/** ... */` JSDoc to every declaration for which TypeScript IntelliSense recognizes documentation, including locals, regardless of exports, access or how clear the name is.
- Document public APIs for callers: role, contract, units, return semantics and failure conditions that types do not convey. Use `@param` and `@returns` when appropriate. For internal declarations explain what the value or operation represents and the assumptions changes must preserve.
- Document the UI or interaction each React component handles, what each prop means or when its callback fires, and what state or operations a custom hook supplies.
- For named test functions document the behavior verified. For test helpers and data describe the preconditions they establish. Since `it(...)` and `test(...)` are calls, state the expected outcome in the Japanese test name.
- Update associated comments in the same change as the behavior or constraint.

## React test boundaries

- Put UI-independent transitions, operation eligibility and request/response updates in reducers or operation modules independent of React/DOM. Test them directly. Keep required state and decisions in the module responsible, rather than reconstructing them in callers or hooks. Hooks connect React updates, subscriptions and actions and manage UI-specific effect lifetimes. Test that boundary. Keep display, input and representative wiring checks in UI tests.
- If a test directly invokes an operation obtained from a hook and triggers a React update, wait for it with `act`. Wait before a later action that needs the updated state. Avoid manual `act` for mock setup, assertions, pure functions or interactions for which the testing library handles updates.

## Verification

- Check `package.json`, the lockfile, existing scripts, Node and package manager versions. Keep the lockfile and use the adopted package manager's reproducible install method, normally `npm ci` with npm and `package-lock.json`. Obtain approval before switching lockfiles.
- Change packages only as needed. After code or test changes run target/related tests and the existing lint, test and build scripts. Check a separate test-code type check when provided.
- After proxy changes, verify connectivity with a running app when possible. Distinguish IDE launch integration from CLI checks and report an untested IDE launch as unverified.
