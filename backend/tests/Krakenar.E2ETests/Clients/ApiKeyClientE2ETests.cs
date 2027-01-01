using Krakenar.Client.ApiKeys;
using Krakenar.Client.Roles;
using Krakenar.Contracts;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
public class ApiKeyClientE2ETests : E2ETests
{
  public ApiKeyClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "API keys should be managed correctly through the API client.")]
  public async Task Given_Realm_When_Client_Then_Success()
  {
    await InitializeRealmAsync();

    KrakenarSettings.Realm = Realm.UniqueSlug;
    using HttpClient roleClient = new();
    RoleClient roles = new(roleClient, KrakenarSettings);
    using HttpClient apiKeyClient = new();
    ApiKeyClient apiKeys = new(apiKeyClient, KrakenarSettings);

    CreateOrReplaceRolePayload createOrReplaceRole = new("editor");
    RoleDto? editor = await roles.ReadAsync(id: null, createOrReplaceRole.UniqueName, RequestOptions);
    if (editor is null)
    {
      CreateOrReplaceRoleResult roleResult = await roles.CreateOrReplaceAsync(createOrReplaceRole, id: null, RequestOptions);
      editor = roleResult.Role;
      Assert.NotNull(editor);
    }

    Guid id = Guid.Parse("95c3507a-91da-491e-bcfa-449cb2309bf1");
    ApiKeyDto? apiKey = await apiKeys.ReadAsync(id, RequestOptions);
    if (apiKey is not null)
    {
      Assert.Null(apiKey.XApiKey);
    }

    CreateOrReplaceApiKeyPayload createOrReplaceApiKey = new("Default API Key");
    CreateOrReplaceApiKeyResult apiKeyResult = await apiKeys.CreateOrReplaceAsync(createOrReplaceApiKey, id, RequestOptions);
    Assert.Equal(apiKeyResult.Created, apiKey is null);
    apiKey = apiKeyResult.ApiKey;
    Assert.NotNull(apiKey);
    Assert.Equal(id, apiKey.Id);
    Assert.Equal(createOrReplaceApiKey.DisplayName, apiKey.DisplayName);
    if (apiKeyResult.Created)
    {
      Assert.False(string.IsNullOrWhiteSpace(apiKey.XApiKey));
    }
    else
    {
      Assert.Null(apiKey.XApiKey);
    }

    UpdateApiKeyPayload updateApiKey = new()
    {
      Description = new Optional<string>("  This is the default API key.  "),
      CustomAttributes = new Dictionary<string, string>
      {
        ["manage_api"] = bool.TrueString
      }
    };
    apiKey = await apiKeys.UpdateAsync(id, updateApiKey, RequestOptions);
    Assert.NotNull(apiKey);
    Assert.Null(apiKey.XApiKey);
    Assert.Equal(createOrReplaceApiKey.DisplayName, apiKey.DisplayName);
    Assert.Equal(updateApiKey.Description.Value?.Trim(), apiKey.Description);
    Assert.Null(apiKey.ExpiresOn);
    Assert.NotNull(updateApiKey.CustomAttributes);
    Assert.Equal(updateApiKey.CustomAttributes.Count, apiKey.CustomAttributes.Count);
    foreach (KeyValuePair<string, string> customAttribute in updateApiKey.CustomAttributes)
    {
      Assert.Equal(customAttribute.Value, apiKey.CustomAttributes[customAttribute.Key]);
    }

    apiKey = await apiKeys.AssignRoleAsync(id, editor.UniqueName.ToUpperInvariant(), RequestOptions);
    Assert.Equal(editor, Assert.Single(apiKey.Roles));

    SearchApiKeysPayload searchApiKeys = new()
    {
      Ids = [apiKey.Id],
      Search = new TextSearch(["^Def"]),
      Limit = 1
    };
    SearchResults<ApiKeyDto> results = await apiKeys.SearchAsync(searchApiKeys, RequestOptions);
    Assert.Equal(1, results.Total);
    apiKey = Assert.Single(results.Items);
    Assert.Equal(id, apiKey.Id);
    Assert.Null(apiKey.XApiKey);

    apiKeyResult = await apiKeys.CreateOrReplaceAsync(createOrReplaceApiKey, id: null, RequestOptions);
    Assert.True(apiKeyResult.Created);
    apiKey = apiKeyResult.ApiKey;
    Assert.NotNull(apiKey);
    Assert.NotNull(apiKey.XApiKey);

    id = apiKey.Id;
    AuthenticateApiKeyPayload authenticatePayload = new(apiKey.XApiKey);
    apiKey = await apiKeys.AuthenticateAsync(authenticatePayload, RequestOptions);
    Assert.Equal(id, apiKey.Id);
    Assert.Null(apiKey.XApiKey);

    apiKey = (await apiKeys.ReadAsync(id, RequestOptions))!;
    Assert.NotNull(apiKey);
    Assert.Null(apiKey.XApiKey);

    apiKey = await apiKeys.UnassignRoleAsync(Guid.Parse("95c3507a-91da-491e-bcfa-449cb2309bf1"), editor.UniqueName, RequestOptions);
    Assert.Empty(apiKey.Roles);

    apiKey = await apiKeys.DeleteAsync(id, RequestOptions);
    Assert.NotNull(apiKey);
    Assert.Equal(id, apiKey.Id);
  }
}
