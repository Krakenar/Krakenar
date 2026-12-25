using Krakenar.Client;
using Krakenar.Client.Contents;
using Krakenar.Client.Localization;
using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Search;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.EndToEnd)]
public class PublishedContentE2ETests : E2ETests
{
  public PublishedContentE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Published contents should be readable without credentials.")]
  public async Task Given_NoCredentials_When_SearchPublished_Then_Ok()
  {
    Uri requestUri = new("/api/contents/published", UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);

    using HttpResponseMessage response = await HttpClient.SendAsync(request);
    response.EnsureSuccessStatusCode();

    SearchResults<PublishedContentLocaleDto>? results = await response.Content.ReadFromJsonAsync<SearchResults<PublishedContentLocaleDto>>(SerializerOptions);
    Assert.NotNull(results);
    Assert.True(results.Total >= 0);
  }

  [Fact(DisplayName = "Published content should be readable by id and key without credentials.")]
  public async Task Given_NoCredentials_When_ReadPublished_Then_Ok()
  {
    await InitializeRealmAsync();

    KrakenarSettings settings = KrakenarSettings with { Realm = Realm.UniqueSlug };
    using HttpClient languageHttpClient = new();
    LanguageClient languages = new(languageHttpClient, settings);
    using HttpClient contentTypeHttpClient = new();
    ContentTypeClient contentTypes = new(contentTypeHttpClient, settings);
    using HttpClient contentHttpClient = new();
    ContentClient contents = new(contentHttpClient, settings);

    LanguageDto english = await EnsureDefaultLanguageAsync(languages);

    string contentTypeName = $"Published{Guid.NewGuid():N}";
    CreateOrReplaceContentTypeResult contentTypeResult = await contentTypes.CreateOrReplaceAsync(
      new CreateOrReplaceContentTypePayload(contentTypeName), id: null, RequestOptions);
    Assert.True(contentTypeResult.Created);

    Guid contentId = Guid.NewGuid();
    string uniqueName = $"published_{contentId:N}";
    CreateOrReplaceContentResult created = await contents.CreateOrReplaceAsync(
      new CreateOrReplaceContentPayload(contentTypeName, uniqueName) { DisplayName = "Anonymous Read" },
      contentId,
      RequestOptions);
    Assert.True(created.Created);

    try
    {
      _ = await contents.SaveLocaleAsync(contentId, english.Locale.Code, new SaveContentLocalePayload(uniqueName)
      {
        DisplayName = "Anonymous Read"
      }, RequestOptions);
      _ = await contents.PublishAsync(contentId, english.Locale.Code, RequestOptions);

      using HttpResponseMessage byId = await ReadPublishedAsync($"/api/contents/{contentId}/published");
      byId.EnsureSuccessStatusCode();
      PublishedContentDto? content = await byId.Content.ReadFromJsonAsync<PublishedContentDto>(SerializerOptions);
      Assert.NotNull(content);
      Assert.Equal(contentId, content.Id);

      using HttpResponseMessage byKey = await ReadPublishedAsync(
        $"/api/contents/types/{contentTypeName}/published/name:{uniqueName}?language={english.Locale.Code}");
      byKey.EnsureSuccessStatusCode();
      content = await byKey.Content.ReadFromJsonAsync<PublishedContentDto>(SerializerOptions);
      Assert.NotNull(content);
      Assert.Equal(contentId, content.Id);
    }
    finally
    {
      _ = await contents.DeleteAsync(contentId, language: null, RequestOptions);
      _ = await contentTypes.DeleteAsync(contentTypeResult.ContentType.Id, RequestOptions);
    }
  }

  private async Task<HttpResponseMessage> ReadPublishedAsync(string path)
  {
    Uri requestUri = new(path, UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    Assert.True(request.Headers.TryAddWithoutValidation(Headers.Realm, Realm.UniqueSlug));
    return await HttpClient.SendAsync(request);
  }

  private async Task<LanguageDto> EnsureDefaultLanguageAsync(LanguageClient languages)
  {
    LanguageDto? english = await languages.ReadAsync(id: null, locale: "en", isDefault: false, RequestOptions);
    if (english is null)
    {
      CreateOrReplaceLanguageResult result = await languages.CreateOrReplaceAsync(new CreateOrReplaceLanguagePayload("en"), id: null, RequestOptions);
      english = result.Language;
      Assert.NotNull(english);
    }
    if (!english.IsDefault)
    {
      english = await languages.SetDefaultAsync(english.Id, RequestOptions);
    }
    return english;
  }
}
