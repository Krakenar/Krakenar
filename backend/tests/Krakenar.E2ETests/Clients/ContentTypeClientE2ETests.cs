using Krakenar.Client.Contents;
using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
public class ContentTypeClientE2ETests : E2ETests
{
  public ContentTypeClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Content Types should be managed correctly through the API client.")]
  public async Task Given_Realm_When_Client_Then_Success()
  {
    await InitializeRealmAsync();

    using HttpClient httpClient = new();
    KrakenarSettings.Realm = Realm.UniqueSlug;
    ContentTypeClient contentTypes = new(httpClient, KrakenarSettings);

    Guid id = Guid.Parse("776cb869-5a91-4ea6-bbd9-b9e40250e099");
    ContentTypeDto? contentType = await contentTypes.ReadAsync(id, uniqueName: null, RequestOptions);

    CreateOrReplaceContentTypePayload createOrReplaceContentType = new("BlogArticle")
    {
      IsInvariant = true
    };
    CreateOrReplaceContentTypeResult contentTypeResult = await contentTypes.CreateOrReplaceAsync(createOrReplaceContentType, id, RequestOptions);
    Assert.Equal(contentTypeResult.Created, contentType is null);
    contentType = contentTypeResult.ContentType;
    Assert.NotNull(contentType);
    Assert.Equal(id, contentType.Id);
    Assert.True(contentType.IsInvariant);
    Assert.Equal(createOrReplaceContentType.UniqueName, contentType.UniqueName);

    UpdateContentTypePayload updateContentType = new()
    {
      IsInvariant = false,
      DisplayName = new Optional<string>(" Blog Article "),
      Description = new Optional<string>("  This is the content type for blog articles.  ")
    };
    contentType = await contentTypes.UpdateAsync(id, updateContentType, RequestOptions);
    Assert.NotNull(contentType);
    Assert.False(contentType.IsInvariant);
    Assert.Equal(createOrReplaceContentType.UniqueName, contentType.UniqueName);
    Assert.Equal(updateContentType.DisplayName.Value?.Trim(), contentType.DisplayName);
    Assert.Equal(updateContentType.Description.Value?.Trim(), contentType.Description);

    contentType = await contentTypes.ReadAsync(id: null, contentType.UniqueName, RequestOptions);
    Assert.NotNull(contentType);
    Assert.Equal(id, contentType.Id);

    SearchContentTypesPayload searchContentTypes = new()
    {
      IsInvariant = false,
      Ids = [contentType.Id],
      Search = new TextSearch(["Article"]),
      Limit = 1
    };
    SearchResults<ContentTypeDto> results = await contentTypes.SearchAsync(searchContentTypes, RequestOptions);
    Assert.Equal(1, results.Total);
    contentType = Assert.Single(results.Items);
    Assert.Equal(id, contentType.Id);

    ContentTypeDto? leftover = await contentTypes.ReadAsync(id: null, uniqueName: "BlogCategory", RequestOptions);
    if (leftover is not null)
    {
      _ = await contentTypes.DeleteAsync(leftover.Id, RequestOptions);
    }

    createOrReplaceContentType.UniqueName = "BlogCategory";
    contentTypeResult = await contentTypes.CreateOrReplaceAsync(createOrReplaceContentType, id: null, RequestOptions);
    Assert.True(contentTypeResult.Created);
    contentType = contentTypeResult.ContentType;
    Assert.NotNull(contentType);
    Assert.Equal(createOrReplaceContentType.UniqueName, contentType.UniqueName);

    contentType = await contentTypes.DeleteAsync(contentType.Id, RequestOptions);
    Assert.NotNull(contentType);
    Assert.Equal(createOrReplaceContentType.UniqueName, contentType.UniqueName);
    Assert.Null(await contentTypes.ReadAsync(contentType.Id, uniqueName: null, RequestOptions));
  }
}
