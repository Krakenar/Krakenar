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

      using HttpResponseMessage search = await ReadPublishedAsync(
        $"/api/contents/published?type={contentTypeResult.ContentType.Id}&language={english.Id}&ids={contentId}");
      search.EnsureSuccessStatusCode();
      SearchResults<PublishedContentLocaleDto>? results = await search.Content.ReadFromJsonAsync<SearchResults<PublishedContentLocaleDto>>(SerializerOptions);
      Assert.NotNull(results);
      PublishedContentLocaleDto locale = Assert.Single(results.Items);
      Assert.Equal(contentId, locale.Content?.Id);
    }
    finally
    {
      _ = await contents.DeleteAsync(contentId, language: null, RequestOptions);
      _ = await contentTypes.DeleteAsync(contentTypeResult.ContentType.Id, RequestOptions);
    }
  }

  [Fact(DisplayName = "Missing published content should return an empty 404 without credentials.")]
  public async Task Given_NoCredentials_When_ReadMissingPublished_Then_EmptyNotFound()
  {
    Guid id = Guid.Parse("00000000-0000-0000-0000-000000000098");
    using HttpResponseMessage byId = await ReadPublishedAsync($"/api/contents/{id}/published", realm: null);
    await AssertEmptyNotFoundAsync(byId);

    using HttpResponseMessage byKey = await ReadPublishedAsync("/api/contents/types/Missing/published/name:missing", realm: null);
    await AssertEmptyNotFoundAsync(byKey);
  }

  private Task<HttpResponseMessage> ReadPublishedAsync(string path) => ReadPublishedAsync(path, Realm.UniqueSlug);

  private async Task<HttpResponseMessage> ReadPublishedAsync(string path, string? realm)
  {
    Uri requestUri = new(path, UriKind.Relative);
    using HttpRequestMessage request = new(HttpMethod.Get, requestUri);
    if (!string.IsNullOrWhiteSpace(realm))
    {
      Assert.True(request.Headers.TryAddWithoutValidation(Headers.Realm, realm));
    }
    return await HttpClient.SendAsync(request);
  }

  private async Task AssertEmptyNotFoundAsync(HttpResponseMessage response)
  {
    Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    Assert.Null(response.Headers.Location);

    string content = await response.Content.ReadAsStringAsync();
    ProblemDetails? problemDetails = JsonSerializer.Deserialize<ProblemDetails>(content, SerializerOptions);
    Assert.NotNull(problemDetails);
    Assert.Equal("https://tools.ietf.org/html/rfc9110#section-15.5.5", problemDetails.Type);
    Assert.Equal("Not Found", problemDetails.Title);
    Assert.Equal((int)HttpStatusCode.NotFound, problemDetails.Status);
    Assert.True(string.IsNullOrWhiteSpace(problemDetails.Detail));
    Assert.Null(problemDetails.Error);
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
