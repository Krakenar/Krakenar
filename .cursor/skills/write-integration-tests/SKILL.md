---
name: write-integration-tests
description: Write xUnit integration tests that call Krakenar services to exercise Core, Infrastructure, EntityFrameworkCore, and PostgreSQL for one or more modules named in the prompt. Use when the user asks to add integration coverage for modules such as Roles, Users, Sessions, or Tokens.
disable-model-invocation: true
---

# Write Integration Tests

## Goal
Write integration tests that call application services and prove Core + Infrastructure + persistence work together against PostgreSQL. Cover success paths and the failure paths that depend on a real store. Do not aim for 100% coverage. Do not repeat cases already proven by unit tests unless the assertion needs the database.

The prompt names one or more modules. If the request is broad, start with the named modules and their required fixtures.

## Hard Rules
- Call `I*Service` from `Krakenar.Contracts`. Do not call handlers, queriers, repositories, or `DbContext` as the act step.
- Repositories, managers, and `KrakenarContext` are allowed for arrange and for persistence assertions.
- Do not include Web, Host, Client, HTTP, controllers, or the frontend.
- Prefer adding or updating files under `backend/tests/`. Change production code only when the user asks, or when the fixture cannot run because a test-only wiring file is missing.
- If production behaviour is wrong or incomplete, let the tests fail. Do not rewrite production code to make the suite green.
- Match existing style: xUnit, Bogus, builders in `backend/tests/Krakenar.Tests/`, and the current `IntegrationTests` fixture.

## What Integration Means
An integration test:
1. Boots Core, Infrastructure, EntityFrameworkCore, and PostgreSQL through `IntegrationTests`.
2. Seeds state with repositories or platform initialization.
3. Calls a service method.
4. Asserts the returned DTO and the persisted side effects.

Unit tests stay responsible for domain invariants, validators, and mocked handler branches. Integration tests stay responsible for uniqueness, lookup, search, cascade/cleanup, token blacklist, realm isolation, and other store-backed behaviour.

## Fixture
Reuse `backend/tests/Krakenar.IntegrationTests/IntegrationTests.cs`.

- Each test class gets its own PostgreSQL database: the connection string replaces `{Database}` with the test class name.
- `InitializeAsync` migrates, truncates, initializes the platform, then sets `TestContext` to the platform admin and a realm.
- Connection string comes from `POSTGRESQLCONNSTR_Krakenar` or `ConnectionStrings:PostgreSQL` in `appsettings.json`.
- If `Categories.Integration` is missing, add `public const string Integration = "Integration";` to `backend/tests/Krakenar.Tests/Categories.cs`.
- If the integration project, solution entry, `appsettings.json`, or service registration is missing, add only the missing test infrastructure.

When the fixture cannot reach PostgreSQL, still write and compile the tests. Run them when a database is available.

## File and Naming Conventions
- One module → one class: `RoleIntegrationTests`, `UserIntegrationTests`, `SessionIntegrationTests`.
- Path: `backend/tests/Krakenar.IntegrationTests/{ModuleFolder}/{Entity}IntegrationTests.cs`.
- Namespace: `Krakenar.{ModuleFolder}` such as `Krakenar.Roles`.
- Class inherits `IntegrationTests` and is marked `[Trait(Traits.Category, Categories.Integration)]`.
- Method names: `Given_{Condition}_When_{Action}_Then_{Outcome}`.
- Display names: V2 integration style, `"It should create a new role."` or `"It should throw UniqueNameAlreadyUsedException when a unique name conflict occurs."`.
- Constructor resolves services with `ServiceProvider.GetRequiredService<T>()`.
- Override `InitializeAsync`, call `await base.InitializeAsync()`, then seed the module aggregate through its repository.
- Keep private helpers for payload creation and repeated assertions.
- Pass `new RequestOptions()` only when a test needs a cancellation token or other request option.

## What to Analyse
For each named module:
1. Read the service interface in `backend/src/Krakenar.Contracts/`.
2. Read the handlers, managers, queriers, repositories, and EF configurations that implement it.
3. Read existing unit tests so integration tests do not clone validator or value-object cases.
4. List unique indexes, foreign keys, search filters, and delete side effects that only PostgreSQL can prove.
5. Inspect `PermissionService` and `TestContext`. Add a permission failure only when the current context can actually deny the action.

## What to Cover
Do not enumerate every DTO field combination. Pick the cases a service consumer depends on.

### Success
- Create when the entity does not exist.
- Replace when the entity exists.
- Update an existing entity.
- Delete, including persisted cleanup of the row and of related collections when the module owns that cleanup.
- Read by identifier and by unique key when the service offers both.
- Search with a realistic combination of ids, text, filters, sort, offset, and limit. Include an empty result when useful.
- Module-specific success flows that persist state: authenticate, sign in, renew, consume a token, send a message, cancel a message.

Assert:
- returned identity, version, actor, and timestamps with `TimeSpan.FromSeconds(10)`
- payload values after trim or normalization
- related DTOs that the querier must load
- database rows with `AsNoTracking()` when the service result is not enough

### Failures that need persistence
Cover these when the module can produce them:
- unique conflicts on create, replace, and update, such as `UniqueNameAlreadyUsedException`, `UniqueSlugAlreadyUsedException`, `LocaleAlreadyUsedException`, `EmailAddressAlreadyUsedException`, `CustomIdentifierAlreadyUsedException`
- `IdAlreadyUsedException` when create is given an existing identifier
- `TooManyResultsException` when `Read` matches more than one identifier
- token blacklist after consume
- missing related aggregates that must exist in the store, such as a role, sender, template, language, or user
- realm isolation: an entity from another realm is not returned and cannot be updated through the current context
- delete or unlink behaviour that depends on foreign keys or join tables
- search behaviour that depends on PostgreSQL text matching, uniqueness, or paging

### Leave to unit tests
- empty or malformed payload validation
- value-object constructors
- domain methods that never touch a repository
- handler branches that only need mocked collaborators

## Workflow
1. Read the fixture, categories, builders, and any existing integration tests.
2. For each named module, read the service surface and the persistence rules.
3. Write the smallest suite that covers the success paths and the persistence-dependent failures above.
4. Compile `backend/tests/Krakenar.IntegrationTests`.
5. If PostgreSQL is reachable, run:
   `dotnet test tests/Krakenar.IntegrationTests --filter "Category=Integration&FullyQualifiedName~{Entity}IntegrationTests"`
   from `backend/`.
6. If a test fails because production is incomplete, keep the failing test and report the gap.

## Additional resources
- For concrete class, assertion, and naming examples, see [examples.md](examples.md).
