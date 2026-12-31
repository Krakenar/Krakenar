# E2E Test Examples

## Client suite

```csharp
using Krakenar.Client.Roles;
using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
public class RoleClientE2ETests : E2ETests
{
  public RoleClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Roles should be managed correctly through the API client.")]
  public async Task Given_Realm_When_Client_Then_Success()
  {
    await InitializeRealmAsync();

    using HttpClient httpClient = new();
    KrakenarSettings.Realm = Realm.UniqueSlug;
    RoleClient roles = new(httpClient, KrakenarSettings);

    Guid id = Guid.Parse("867002d9-68ae-409c-9bb3-ba1cbc14a7ff");
    RoleDto? role = await roles.ReadAsync(id, uniqueName: null, RequestOptions);

    CreateOrReplaceRolePayload payload = new("admin");
    CreateOrReplaceRoleResult result = await roles.CreateOrReplaceAsync(payload, id, RequestOptions);
    Assert.Equal(result.Created, role is null);
    role = result.Role;
    Assert.NotNull(role);
    Assert.Equal(id, role.Id);
    Assert.Equal(payload.UniqueName, role.UniqueName);
  }
}
```

Use a stable identifier for shared-realm entities. Read first so a second run replaces instead of failing on a unique conflict.

## Realm-scoped side effect

```csharp
CreateOrReplaceRealmResult created = await realms.CreateOrReplaceAsync(
  new CreateOrReplaceRealmPayload("e2e-created") { DisplayName = "E2E Created" },
  id: null,
  RequestOptions);
Assert.True(created.Created);

using HttpClient languageHttpClient = new();
LanguageClient languages = new(languageHttpClient, KrakenarSettings with { Realm = created.Realm.UniqueSlug });
LanguageDto? defaultLanguage = await languages.ReadAsync(id: null, locale: null, isDefault: true, RequestOptions);
Assert.NotNull(defaultLanguage);
Assert.True(defaultLanguage.IsDefault);
Assert.Equal("en", defaultLanguage.Locale.Code);
Assert.Equal(created.Realm.Id, defaultLanguage.Realm?.Id);
```

Delete the disposable realm in the same test after the assertion.

## HTTP failure

```csharp
[Fact(DisplayName = "Missing entities should return 404 Not Found.")]
public async Task Given_MissingRealm_When_Delete_Then_NotFound()
{
  Guid id = Guid.Parse("00000000-0000-0000-0000-000000000001");
  using HttpResponseMessage response = await SendAuthenticatedAsync(HttpMethod.Delete, $"/api/realms/{id}");
  await AssertProblemDetailsAsync(response, HttpStatusCode.NotFound, "EntityNotFound");
}
```

Send Basic credentials unless the case is about anonymous access. Assert `ProblemDetails.Error.Code` when the host returns one.

## Host configuration

```csharp
[Collection(nameof(AlternateHostCollection))]
[Trait(Traits.Category, Categories.EndToEnd)]
public class AccountE2ETests : E2ETests
{
  private readonly AlternateHostFixture _alternateHost;

  public AccountE2ETests(AlternateHostFixture alternateHost) : base()
  {
    _alternateHost = alternateHost;
  }
}
```

Use the existing collection fixture. Create the client from `_alternateHost.Host.CreateClient(...)` when the case depends on alternate host options.
