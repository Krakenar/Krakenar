---
name: write-e2e-tests
description: Write xUnit end-to-end tests that call a running Krakenar host through Krakenar.Client or raw HTTP. Use when the user asks to add or update E2E coverage for API clients, controllers, authentication, host configuration, or HTTP status mapping.
disable-model-invocation: true
---

# Write E2E Tests

## Goal
Write end-to-end tests that prove the running host, HTTP pipeline, and API clients work together. Cover the success path a consumer uses and the HTTP failures that only appear over the wire. Do not aim for 100% coverage. Do not repeat unit or integration cases unless the assertion needs HTTP, authentication, headers, or host configuration.

The prompt names one or more areas. If the request is broad, start with the named clients, controllers, or host behaviours.

## Hard Rules
- Call the running host. Use `Krakenar.Client` clients or `HttpClient` / `RawHttp`. Do not call handlers, services, repositories, or `DbContext` as the act step.
- Prefer adding or updating files under `backend/tests/`. Change production code only when the user asks, or when the fixture cannot run because a test-only wiring file is missing.
- If production behaviour is wrong or incomplete, let the tests fail. Do not rewrite production code to make the suite green.
- Match existing style: xUnit, the current `E2ETests` fixture, and the clients already used in `backend/tests/Krakenar.E2ETests/`.
- Keep E2E settings in `appsettings.json` copied to `krakenar.e2e.json`. Do not copy them as `appsettings.json` in the test output: that file belongs to `Krakenar.Host`.
- Use a direct database arrange step only when HTTP cannot produce the required state, such as removing a default language that the API refuses to delete.

## What E2E Means
An E2E test:
1. Talks to a host already listening at `Krakenar:BaseUrl`, usually `http://localhost:8096`.
2. Authenticates with the configured Basic credentials unless the case is about missing or invalid credentials.
3. Arranges shared or disposable state through the API.
4. Calls a client method or HTTP endpoint.
5. Asserts the DTO, status code, headers, or ProblemDetails payload.

Unit tests stay responsible for domain invariants and mocked handlers. Integration tests stay responsible for service + PostgreSQL behaviour. E2E tests stay responsible for routing, serialization, authentication schemes, realm headers, ProblemDetails, client exceptions, and host options.

## Fixture
Reuse `backend/tests/Krakenar.E2ETests/E2ETests.cs`.

- `E2ETests` loads `krakenar.e2e.json`, user secrets, and `KrakenarSettings`.
- `InitializeRealmAsync` creates or replaces the shared realm `e2e-tests` with a stable identifier. Call it when the test needs a realm context.
- Set `KrakenarSettings.Realm` or pass `KrakenarSettings with { Realm = slug }` before constructing a realm-scoped client.
- Host-option cases use `AlternateHost` and the existing collection fixtures in `AlternateHostFixture.cs`.
- The category trait is `[Trait(Traits.Category, Categories.EndToEnd)]`. The constant value is `E2E`.
- If `Categories.EndToEnd` is missing, add `public const string EndToEnd = "E2E";` to `backend/tests/Krakenar.Tests/Categories.cs`.

E2E tests share one host database. They are not isolated like integration-test databases. Arrange idempotently: read first, then create or replace with a stable identifier when the entity is part of the shared realm.

When the host is unreachable or is not running the current build, still write and compile the tests. Run them when a current host is available.

## File and Naming Conventions
- Client suites: `backend/tests/Krakenar.E2ETests/Clients/{Entity}ClientE2ETests.cs`, namespace `Krakenar.Clients`.
- HTTP pipeline suites: `backend/tests/Krakenar.E2ETests/Web/{Concern}E2ETests.cs`, namespace `Krakenar.Web`.
- Host configuration suites: `backend/tests/Krakenar.E2ETests/Host/{Concern}E2ETests.cs`, namespace `Krakenar.Host`.
- Class inherits `E2ETests`.
- Client happy-path methods often use `Given_Realm_When_Client_Then_Success`. Other methods use `Given_{Condition}_When_{Action}_Then_{Outcome}`.
- Display names describe the observable HTTP or client outcome, for example `"Realms should be managed correctly through the API client."` or `"Missing resources should return 404 Not Found."`.
- Create a fresh `HttpClient` per client instance. Dispose it with `using`.
- Pass the fixture `RequestOptions` unless the case needs a subject, cancellation token, or other option.
- Keep private helpers for repeated HTTP arrange, cleanup, and ProblemDetails assertions.
- Delete disposable realms, users, and other leftovers in `finally` when the test created them.

## What to Analyse
For each named area:
1. Read the client in `backend/src/Krakenar.Client/` and the controller in `backend/src/Krakenar.Web/`.
2. Read the contracts payloads and DTOs.
3. Read existing E2E tests for that client or concern so new tests reuse helpers and stable identifiers.
4. Read unit and integration tests so E2E does not clone validator or persistence cases.
5. Note authentication, realm header, and permission requirements.
6. Note host options that change the HTTP result, such as `ExposeErrorDetail`, CORS, HSTS, or disabled Basic authentication.

## What to Cover
Pick the cases an API or client consumer depends on.

### Success
- Client create, read, update, replace, search, and delete when the suite is a client happy path.
- Read by identifier and by unique key when the API offers both.
- Search with a realistic combination of ids, text, sort, offset, and limit.
- Realm-scoped calls send the realm slug and receive realm-scoped DTOs.
- Side effects visible through HTTP, such as a default language created with a new realm.

Assert:
- returned identity and payload values after trim or normalization
- related DTOs the API must load
- HTTP 200/201 behaviour through the client result, including `Created` on create-or-replace

### HTTP failures
Cover these when the area can produce them:
- 400 validation failures and `KrakenarClientException`
- 401 missing, malformed, or invalid credentials
- 403 permission or impersonation failures
- 404 missing resources
- 409 conflicts such as unique name, unique slug, or locale already used
- 500 unmapped exceptions, with and without `ExposeErrorDetail`
- realm isolation over HTTP: an entity from another realm is not returned

Assert status code, ProblemDetails `Error.Code` when the API returns one, and client exception mapping.

### Leave to unit or integration tests
- value-object constructors and FluentValidation property matrices
- handler branches that only need mocked collaborators
- uniqueness, cascade, and search cases already proven against PostgreSQL, unless the HTTP mapping itself is the subject

## Shared-state rules
- The shared `e2e-tests` realm survives across runs. Tests that need English as default must read it first. Creating a language through the API does not make it default, and `SetDefault` requires an existing default.
- Creating a realm through the API also creates that realm default language. Tests that mutate languages or the default language should use a disposable realm. Tests that need a realm without a default language must arrange that state explicitly, then delete the disposable realm.
- Do not delete the shared `e2e-tests` realm.
- Use unique slugs or names with a GUID suffix for disposable realms and users.

## Workflow
1. Read the fixture, categories, existing E2E tests, and the named client or controller.
2. Write the smallest suite that covers the HTTP success path and the HTTP failures above.
3. Compile `backend/tests/Krakenar.E2ETests`.
4. If a current host is reachable at `Krakenar:BaseUrl`, run:
   `dotnet test tests/Krakenar.E2ETests --filter "Category=E2E&FullyQualifiedName~{Concern}E2ETests"`
   from `backend/`.
5. If a test fails because production is incomplete, keep the failing test and report the gap.
6. If a test fails because the host is stale, rebuild or restart the host and rerun. Do not weaken the assertion to match an old process.

## Additional resources
- For concrete class, assertion, and naming examples, see [examples.md](examples.md).
