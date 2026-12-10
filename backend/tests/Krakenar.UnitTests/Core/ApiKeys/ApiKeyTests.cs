using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Core.Actors;
using Krakenar.Core.ApiKeys.Events;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;

namespace Krakenar.Core.ApiKeys;

[Trait(Traits.Category, Categories.Unit)]
public class ApiKeyTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "Constructor: it should create an API key and raise ApiKeyCreated.")]
  public void Given_ValidArguments_When_Constructed_Then_ApiKeyCreated()
  {
    RealmId realmId = RealmId.NewId();
    Guid id = _faker.Random.Guid();
    ApiKeyId apiKeyId = new(realmId, id);
    FakePassword secret = new("encoded-secret");
    DateTime createdOn = new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);
    ActingParty party = new ActingPartyBuilder().WithPrincipal(ActorId.System).Build();

    ApiKey apiKey = new(apiKeyId, secret, new DisplayName("  My API Key  "), createdOn, party);

    Assert.Equal(apiKeyId, apiKey.Id);
    Assert.Equal(realmId, apiKey.RealmId);
    Assert.Equal(id, apiKey.EntityId);
    Assert.Equal("encoded-secret", apiKey.SecretHash);
    Assert.Equal("My API Key", apiKey.DisplayName.Value);
    Assert.Null(apiKey.Description);
    Assert.Null(apiKey.ExpiresOn);
    Assert.Empty(apiKey.CustomAttributes);
    Assert.Empty(apiKey.RoleIds);
    Assert.Equal(1, apiKey.Version);
    Assert.False(apiKey.IsDeleted);
    Assert.Equal(createdOn, apiKey.CreatedOn);
    Assert.Equal(ActorId.System, apiKey.CreatedBy);

    EntityKey entityKey = apiKey.GetEntityKey();
    Assert.Equal(ApiKey.EntityType, entityKey.Type);
    Assert.Equal(id, entityKey.Id);
    Assert.Equal(realmId, entityKey.RealmId);

    ApiKeyCreated @event = Assert.IsType<ApiKeyCreated>(Assert.Single(apiKey.Changes));
    Assert.Equal("encoded-secret", @event.SecretHash);
    Assert.Equal("My API Key", @event.DisplayName.Value);
  }

  [Fact(DisplayName = "Update: it should update properties and ignore unchanged values.")]
  public void Given_Changes_When_Update_Then_Updated()
  {
    ApiKey apiKey = CreateApiKey();
    apiKey.ClearChanges();
    DateTime expiresOn = new(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    Dictionary<Identifier, CustomAttributeValue> customAttributes = new()
    {
      [new Identifier("env")] = new CustomAttributeValue("prod")
    };

    apiKey.Update(
      new DisplayName("Updated Key"),
      new Optional<Description>(new Description("Production key")),
      new Optional<DateTime?>(expiresOn),
      customAttributes);

    Assert.Equal("Updated Key", apiKey.DisplayName.Value);
    Assert.Equal("Production key", apiKey.Description?.Value);
    Assert.Equal(expiresOn, apiKey.ExpiresOn);
    Assert.Single(apiKey.CustomAttributes);
    Assert.Equal("prod", apiKey.CustomAttributes[new Identifier("env")].Value);
    Assert.IsType<ApiKeyUpdated>(Assert.Single(apiKey.Changes));

    apiKey.ClearChanges();
    apiKey.Update(
      new DisplayName("Updated Key"),
      new Optional<Description>(new Description("Production key")),
      new Optional<DateTime?>(expiresOn),
      customAttributes);

    Assert.False(apiKey.HasChanges);
  }

  [Fact(DisplayName = "IsExpired: it should handle null, future, exact boundary, and past expiration.")]
  public void Given_ExpiresOn_When_IsExpired_Then_EvaluatedAtBoundary()
  {
    DateTime now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
    ApiKey apiKey = CreateApiKey();

    Assert.False(apiKey.IsExpired(now));

    apiKey.Update(null, null, new Optional<DateTime?>(now.AddSeconds(1)), null);
    Assert.False(apiKey.IsExpired(now));

    apiKey.Update(null, null, new Optional<DateTime?>(now), null);
    Assert.True(apiKey.IsExpired(now));

    apiKey.Update(null, null, new Optional<DateTime?>(now.AddSeconds(-1)), null);
    Assert.True(apiKey.IsExpired(now));
  }

  [Fact(DisplayName = "Assign/Unassign: it should assign and unassign roles idempotently.")]
  public void Given_SameRealmRole_When_AssignAndUnassign_Then_Updated()
  {
    Realm realm = new RealmBuilder().Build();
    ApiKey apiKey = CreateApiKey(realm.Id);
    Role role = new RoleBuilder().WithRealm(realm).WithUniqueName("reader").Build();
    apiKey.ClearChanges();

    apiKey.Assign(role);
    Assert.True(apiKey.HasRole(role));
    Assert.IsType<ApiKeyRoleAssigned>(Assert.Single(apiKey.Changes));

    apiKey.ClearChanges();
    apiKey.Assign(role);
    Assert.False(apiKey.HasChanges);

    apiKey.Unassign(role);
    Assert.False(apiKey.HasRole(role));
    Assert.IsType<ApiKeyRoleUnassigned>(Assert.Single(apiKey.Changes));

    apiKey.ClearChanges();
    apiKey.Unassign(role);
    Assert.False(apiKey.HasChanges);
  }

  [Fact(DisplayName = "Assign/Unassign: it should throw RealmMismatchException when the role belongs to another realm.")]
  public void Given_DifferentRealmRole_When_AssignOrUnassign_Then_RealmMismatchException()
  {
    Realm apiKeyRealm = new RealmBuilder().Build();
    Realm roleRealm = new RealmBuilder().Build();
    ApiKey apiKey = CreateApiKey(apiKeyRealm.Id);
    Role role = new RoleBuilder().WithRealm(roleRealm).WithUniqueName("reader").Build();

    Assert.Throws<RealmMismatchException>(() => apiKey.Assign(role));
    Assert.Throws<RealmMismatchException>(() => apiKey.Unassign(role));
  }

  [Fact(DisplayName = "Delete: it should delete the API key once.")]
  public void Given_ApiKey_When_Delete_Then_DeletedOnce()
  {
    ApiKey apiKey = CreateApiKey();
    apiKey.ClearChanges();

    apiKey.Delete();
    Assert.True(apiKey.IsDeleted);
    Assert.IsType<ApiKeyDeleted>(Assert.Single(apiKey.Changes));

    apiKey.ClearChanges();
    apiKey.Delete();
    Assert.False(apiKey.HasChanges);
  }

  private static ApiKey CreateApiKey(RealmId? realmId = null) => new(
    ApiKeyId.NewId(realmId),
    new FakePassword("hashed"),
    new DisplayName("Test Key"));
}
