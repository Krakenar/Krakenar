using Krakenar.Client.Localization;
using Krakenar.Client.Realms;
using Krakenar.Contracts;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Search;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
public class RealmClientE2ETests : E2ETests
{
  public RealmClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Realms should be managed correctly through the API client.")]
  public async Task Given_Realm_When_Client_Then_Success()
  {
    await InitializeRealmAsync();

    using HttpClient httpClient = new();
    RealmClient realms = new(httpClient, KrakenarSettings);

    RealmDto? realm = await realms.ReadAsync(Realm.Id, uniqueSlug: null, RequestOptions);
    Assert.NotNull(realm);
    Assert.Equal(Realm.Id, realm.Id);

    realm = await realms.ReadAsync(id: null, realm.UniqueSlug, RequestOptions);
    Assert.NotNull(realm);
    Assert.Equal(Realm.Id, realm.Id);

    UpdateRealmPayload updateRealm = new()
    {
      Description = new Optional<string>("  This is the realm for End-to-End (E2E) tests.  "),
      CustomAttributes = new Dictionary<string, string>
      {
        ["key"] = "value"
      }
    };
    realm = await realms.UpdateAsync(Realm.Id, updateRealm, RequestOptions);
    Assert.NotNull(realm);
    Assert.Equal(Realm.Id, realm.Id);

    realm = await realms.RotateSigningKeyAsync(Realm.Id, RequestOptions);
    Assert.NotNull(realm);
    Assert.Equal(Realm.Id, realm.Id);

    CreateOrReplaceRealmPayload createRealm = new($"e2e-created-{Guid.NewGuid():N}")
    {
      DisplayName = "E2E Created"
    };
    CreateOrReplaceRealmResult created = await realms.CreateOrReplaceAsync(createRealm, id: null, RequestOptions);
    Assert.True(created.Created);
    RealmDto createdRealm = created.Realm;
    try
    {
      Assert.NotEqual(Realm.Id, createdRealm.Id);
      Assert.Equal(createRealm.UniqueSlug, createdRealm.UniqueSlug);

      using HttpClient languageHttpClient = new();
      LanguageClient languages = new(languageHttpClient, KrakenarSettings with { Realm = createdRealm.UniqueSlug });
      LanguageDto? defaultLanguage = await languages.ReadAsync(id: null, locale: null, isDefault: true, RequestOptions);
      Assert.NotNull(defaultLanguage);
      Assert.True(defaultLanguage.IsDefault);
      Assert.Equal("en", defaultLanguage.Locale.Code);
      Assert.Equal(createdRealm.Id, defaultLanguage.Realm?.Id);

      SearchRealmsPayload searchRealms = new()
      {
        Ids = [Realm.Id, createdRealm.Id],
        Search = new TextSearch(["e2e"]),
        Limit = 2
      };
      SearchResults<RealmDto> results = await realms.SearchAsync(searchRealms, RequestOptions);
      Assert.Equal(2, results.Total);
      Assert.Equal(2, results.Items.Count);
      Assert.Contains(results.Items, item => item.Id == Realm.Id);
      Assert.Contains(results.Items, item => item.Id == createdRealm.Id);
    }
    finally
    {
      RealmDto deleted = await realms.DeleteAsync(createdRealm.Id, RequestOptions);
      Assert.Equal(createdRealm.Id, deleted.Id);
    }
  }
}
