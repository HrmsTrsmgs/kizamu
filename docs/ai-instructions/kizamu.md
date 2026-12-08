# Kizamu development instructions

## Project purpose

Make Kizamu easy for third parties to build, test, use and review. Favor quick recording, a clear UI, separation of responsibilities, local changes and testability over feature count. See the [product concept](../concept.md). Check the corresponding item in GitHub Project #1 for planned work and its order.

## Product design

* Separate recording time from classifying, editing, managing and aggregating it. Allow starting without a project, category, reporting attributes or prior project administration. Support later classification. Give recording its own screen.
* In the MVP, the project alone distinguishes kinds of work. Treat an unspecified project as a default kind. Allow one active record per project, with different projects running concurrently. Starting a record or switching project tabs preserves other records. Ending a record requires an explicit action on it.
* Later, represent work under a project as a tree of generic nodes with no depth-specific meanings. Optimize the default UI for shallow trees without unnecessarily restricting data depth. Keep recording at any node possible. Consider nodes after login and per-user data isolation, outside the MVP.
* Switching tabs among registered projects while retaining each recording state is a defining feature. Keep management inexpensive and let users choose how to classify and manage work.

## Implementation scope and integrations

* Add screens, layers, types, interfaces and persistence when needed. Time allocation is a supporting feature. Wait for confirmed specifications before adding local storage, server persistence, login or user management.
* Design Kizamu independently of Clockify and its data model. Integrate through an external interoperability boundary. The MVP sends only completed Kizamu records to Clockify and excludes imports. For simultaneous records, distinguish original timestamps and allocation ratios retained locally from time credited to Clockify. See Issue #53 for overlapping time allocation.
* For AsData integration, examine SpreadsheetAsData for Excel and DocumentAsData for DOCX. Verify supported formats and browser compatibility against their implementations, tests and constraints before adoption. Distinguish reading/writing DOCX data from PDF rendering and layout calculation.
* When adopting or updating AsData, use any guides or skills the library publishes for that release. Record the adopted version in the Kizamu dependency declarations. Manage Kizamu-specific settings and changes here and test the affected usage paths.
* If the library needs a change or release, cross-link its work item with the Kizamu adoption or update item using publicly shareable references. Confirm the upstream release. Complete the Kizamu update or adoption after verifying the usage paths against the adopted version.

## Domain and UI test responsibilities

* Model `User`, `Project` and `TimeRecord` in both shared Domains. Authentication identifies a person and connects the Domain user to business operations. Match model meanings, public contracts and direct Domain tests across languages.
* An authenticated user operates on their own records. Establish that context by specifying the user, then expose start, end and list operations. Avoid storage-filter names such as `TimeRecordsByOwner` and ambiguous terms such as `Owner`. In Application, use role suffixes such as `Operation` or `Operations` when a name could suggest a Domain model or collection.
* Use Domain models for business operations and UI state. Select a `Project` and end the screen's `TimeRecord`. Convert to IDs at boundaries such as HTTP or storage lookup. Convert DTOs at the API call boundary and keep DTO construction, reading and wire formats there.
* Screens render and wire input. Put Blazor state/operations in a ViewModel, adding one when needed. In React, keep transitions, operations and async request control independent of React/DOM in reducers or operation modules. Hooks connect React, update, subscribe and manage UI effects. Put business rules in Domain, communication and DTO mapping in communication services. Keep these boundaries even for small features.
* Follow the personal AGENTS test rules or the [bundled test rules](common.md#test-design-and-setup). Use shared TDD phase rules for API design and skipped tests.

| Contract under test | Primary boundary |
| --- | --- |
| Business rules and transitions | Domain |
| Use-case coordination, storage delegation and failure outcomes | Public Application operations |
| Selection, display state, available actions, request control and response-driven updates | Blazor ViewModels, React reducers/operation modules |
| React connections, subscriptions, updates and lifetime of UI effects | React hooks |
| HTTP routes, formats and DTO mapping | Infrastructure or API boundary |
| Display, input and a representative user action reaching inner operations | Client screens/components |

* Directly test ViewModel operations and reducer transitions without rendering. When setup or mocks obscure the specification, reconsider its boundary and required observations.
* Before removing or merging tests, compare line/branch coverage and map each formerly exercised path to a remaining test. Check externally visible contracts and connections even when totals match. Remove paths proven unreachable from types, public contracts and actual callers. Keep reachable branches and maintain or add their tests. Make inputs required when every internal caller supplies them. Avoid optional arguments and defaults added solely to simplify test setup.
* Align Blazor and React preconditions, actions and outcomes using [shared UI components and state](#shared-ui-components-and-state). See [D003](../decisions.md#d003画面の状態はdomainで扱いdtoは通信境界で変換する) and [D008](../decisions.md#d008viewmodelと通信サービスを分け内側の仕様を直接テストする) for the rationale.

## Shared UI components and state

* Give each state with a single meaning one owner, including the selected tab and the target to end. Components display that value and call owner operations. Distinguish states with different meanings even if both use `TimeRecord`. The active record displayed by the controls is the target they end. Derive project lists from official associations. Leave missing associations unassigned until implemented. Retain the request target across async work and apply its result accordingly.
* Pass shared components display values and input actions. The screen composition owns authentication, creation of communication services and ViewModel wiring. Support multiple instances with correctly matched headings and input references. Test initialization, disposal and product-required replacements at their own boundaries. Test convenience alone does not justify authenticated initial state, temporary absence of services or replacement as product contracts.
* When screens share transitions or action availability, place and test the rules directly in a ViewModel, reducer or operation module. Treat lifetimes such as per-user state and disposal on logout the same way. Test display, input and representative wiring on screens, React connections and UI effects at hooks.
* Test confirmed external contracts in Blazor and React with the same preconditions, actions and observable results. Structure each implementation for its framework. Resolve disagreements against the use case and confirmed specification. If a list's purpose is undecided, establish what information it must show before comparing order.
* Put framework-independent shared CSS/browser JavaScript in `src/libraries/web-ui/`, with independently runnable tests in `tests/libraries/web-ui/`. Each client reads configuration, wires its framework and bundles the library for distribution. Name extractions from either implementation for their role. For shared CSS, check selectors, scope, load order, normal/narrow widths, focus indicators and each client's independent build and delivery.

## Development environment and documentation

### Naming classes, types and modules

* Name classes, interfaces, records, types, modules and UI components so their subject and responsibility are clear without opening the implementation or namespace.
* If a long name uses `And` to join unrelated concepts or actions, inspect state, operations and reasons for change. Separate independently meaningful responsibilities that change independently and coordinate them in a higher-level model. A factory creates objects without managing storage. Separate unrelated ID generation and clock access. Avoid vague umbrella names and splitting solely by word count.
* Use natural business concepts such as `TimeRecord`, `Project` and `User` in Domain. Exclude storage filters, wire formats and assumptions applying to every object from their names. Outside Domain, normally name types for the subject or purpose plus the responsibility suffix. Apply the table consistently by actual role across layers.

| Responsibility | Suffix | Current example |
| --- | --- | --- |
| Coordinate/execute one business operation | `Operation` | Current recording operations are grouped under `Operations` |
| Public entry for related operations | `Operations` | `TimeRecordOperations` |
| Operation outcome | `Result` | `GetTimeRecordResult` |
| Create objects | `Factory` | `TimeRecordOperationsFactory` |
| Provide or obtain a resource/capability | `Provider` | `UserTimeRecordRepositoryProvider` |
| Store/retrieve business objects | `Repository` | `TimeRecordRepository` |
| Frontend contract for an external service | `Gateway` | `TimeRecordGateway` |
| HTTP client implementation | `ApiClient` | `TimeRecordApiClient` |
| HTTP endpoint | `Endpoint` | `EndTimeRecordEndpoint` |
| HTTP response data | `Response` | `TimeRecordResponse` |
| Convert between types/models | `Mapper` | `TimeRecordResponseMapper` |
| Authenticate / verify | `Authentication` / `Verifier` | `TimeRecordEndpointAuthentication` / `GoogleIdTokenVerifier` |
| State and operations of a screen or part of it | `ViewModel` | `TimeRecorderViewModel`, `TimeRecordListViewModel` |
| State value, e.g. reducer input/output | `ViewState` | `TimeRecorderViewState` |
| Pure state/action-to-next-state function or module | `Reducer` | `timeRecordListReducer` |
| Display-only data | `ViewData` | `TimeRecordViewData` |
| Action directing a UI state transition | `ViewAction` | `TimeRecordListViewAction` |
| UI notice | `ViewNotice` | `TimeRecorderViewNotice` |
| UI session | `ViewSession` | `RecordingViewSession` |
| Screen or component responsible for display | `View` | `TimeRecordListView` |
| Dialog / panel / tabs / controls | `Dialog` / `Panel` / `Tabs` / `Controls` | `ProjectRegistrationDialog` / `TimeRecorderPanel` / `ProjectTabs` / `AuthenticationControls` |
| Track state or work in progress | `Tracker` | `TimeRecordLoadTracker`, `TimeRecordEndTargetTracker` |
| Measure time or update periodically | `Timer` | `TimeRecordDurationRefreshTimer` |
| Connect or bind objects | `Binding` | `TimeRecordGatewayBinding` |
| Render | `Renderer` | `GoogleSignInButtonRenderer` |
| Format text or other display values | `Formatter` | `TimeRecordTimesFormatter` |
| Inspect state or structure | `Inspector` | `AssemblyReferenceInspector` |
| Read information | `Reader` | `HeadingReferenceReader` |
| Record observations | `Recorder` | `BackendRequestRecorder` |
| Prepare a test environment or shared preconditions | `Fixture` | `SigningKeyFixture` |
| Extension methods | `Extensions` | `RecordingServiceCollectionExtensions` |
| Exception | `Exception` | `TimeRecordNotFoundException` |
| Test class | `Tests` | `TimeRecordLoadTrackerTests` |

* Keep state and behavior specific to it in one responsible model or module. Separate a model only for a distinct responsibility and name its subject and operations. Use `ViewModel` for a model managing screen state and operations, and `ViewState` only for a state value. Place pure reducer state values and their transitions in the same module. Avoid creating a reducer mechanically for each ViewModel.
* Select the concrete role from each multi-suffix row. Use `Authentication` for authentication and `Verifier` for token or similar validation. Use `Repository` for storage, `RepositoryProvider` for its provider and prefixes such as `InMemory` when implementation distinctions matter.
* Clarify vague terms such as `Store`, `Sources`, `Connection` and `Session` with the table's role name. For a newly needed responsibility, use an existing suffix where its meaning fits, otherwise add a distinct suffix to the convention.
* Align role names across C# and TypeScript while following language conventions, including C# interface prefix `I` and React hook prefix `use`. Align concept names across implementations such as a class and a reducer, choosing suffixes for actual roles. Keep filenames, test names and files, references and responsibility comments consistent. Avoid redundant suffixes when `Dialog`, `Panel` or `Tabs` already states the role. When adding, changing or refactoring a type, check related types. Favor a precise responsibility over brevity.

### Project layout and development

* Separate top-level `src/` and `tests/` by role and technology. Place business APIs under `src/backends/<technology>/`, frontends under `src/frontends/<language-or-runtime>/<client>/`, shared Domains under `src/domains/<language-or-runtime>/` and corresponding tests under `tests/`. Organize layers by feature/business concept such as authentication, projects or records. Mirror responsibilities in unit-test projects. Place cross-boundary tests and shared helpers by role. Keep each implementation independently buildable and testable.
* Share .NET test helpers through class libraries scoped to their consumers. Put helpers shared across .NET tests in `tests/TestSupport/Kizamu.TestSupport.csproj`, ASP.NET Core helpers live in `tests/backends/aspnetcore/TestSupport/Kizamu.Backend.AspNetCore.TestSupport.csproj`, and Blazor helpers in `tests/frontends/dotnet/blazor/TestSupport/Kizamu.Frontend.Blazor.TestSupport.csproj`. Reference helper libraries through `ProjectReference` from test runners only. Keep common helpers independent of product-specific projects.
* The first MVP implementation is ASP.NET Core and Blazor WebAssembly. Port existing start, end, list and time display to Blazor before the remaining MVP features. For backend changes check ASP.NET Core and Node together. For frontend changes check Blazor and React together, including their tests. If one is developed first, check and update its counterpart before moving on. Keep the .NET business API separate from the UI host. Node also serves only the business API.
* Honor the supported configurations of individual features. Porting Word and Excel I/O (Issue #39 and Issue #40) to every configuration is optional for the MVP.
* Design interoperability around a language-independent HTTP contract in `contracts/openapi.yaml`. Plan to generate per-language wire DTOs under `src/api/<language-or-runtime>/` separately from Domain. Add contracts and generated artifacts only when needed. Consider client generation separately. Evaluate generator support for evolving languages/runtimes, speed of feature support, extensibility, release history and actual output. Approval to generate DTOs covers only DTOs. Confirm new dependencies before adding them.
* Share a browser-compatible .NET Domain between ASP.NET Core and Blazor, or a runtime-independent TypeScript Domain between Node and React, when they need the same business logic. Keep Domain independent of DTOs. Application/Infrastructure sharing, a common internal model for all consumers and direct cross-language library references are separate decisions.
* Name implementation-specific .NET projects and namespaces `Kizamu.<area>.<technology>.<role>`. Use `Kizamu.Backend.AspNetCore.Api`, `Application` and `Infrastructure`, and `Kizamu.Frontend.Blazor.Client`, `Server`, `Presentation` and `Infrastructure`. Client/Server are a pair within one UI. Reserve Server for that role. Use `Kizamu.Domain` for shared Domain and `Kizamu.Api.Contracts` for future wire DTOs.
* Use lowercase hyphenated npm package names, e.g. `kizamu-frontend-react`, `kizamu-backend-node`, and future `kizamu-domain-typescript`, `kizamu-api-typescript`. Name test runners with .NET `.Tests` or npm `-tests`, match `.esproj` names to npm, and suffix shared .NET test libraries with `.TestSupport`. Reserve planned names until projects are needed.
* Place the UI host/API relay on the frontend in a separate project from the business API. Support separate or colocated deployments. They currently run in separate processes. Blazor Server proxies `/api/...` with YARP using only the configured backend URL and no implementation reference. React follows the same split with Vite proxy in development. The production server already relays APIs and serves static files via serve-handler. Decide SSR/Auto separately.
* Manage npm product/test packages through root workspaces. Install dependencies and update the lockfile at the root. Disable per-`.esproj` automatic `npm install` to keep one lockfile. Treat physical layout, Visual Studio solution layout and release combinations independently.
* Use Visual Studio by default for development, diff review, debugging and test review, including React and Node and any server/client combination. Support Visual Studio Code by keeping build/test operations available via `dotnet` and `npm`. IDE settings assist these operations. Maintain one set of sources and build procedures.
* Launch combinations through IDE multi-project startup or equivalent. Avoid SPA proxy startup of the frontend dev server from the business API. Keep React's Vite API proxy and preserve recording and display behavior across launch/deployment choices.
* Release each business API and frontend independently. Put libraries shared by .NET frontends under `src/frontends/dotnet/libraries/`, shared operations in `application/` and shared communication in `infrastructure/`. Reference the necessary projects from each client. Distinguish individual release artifacts from end-user combinations. Plan to distribute ASP.NET Core plus Blazor first. Describe only implemented release procedures and verified combinations as available. Avoid complex custom launch infrastructure and speculative shared libraries.
* When asked to create a PR, follow the [shared integration procedure](common.md#git-and-worktrees) through merge. Honor stops for PR creation only, review or deferred merge. Keep README run, build, test and lint instructions aligned with verified configurations. Use Japanese for user documentation and UI and standard English language conventions for product identifiers. Japanese test identifiers follow the technology conventions for readable specifications. Describe available features accurately in the README and UI.
* Compare the corresponding GitHub Project item with the current implementation, then confirm the next specification in small units.
