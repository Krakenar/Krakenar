using Krakenar.Client.Contents;
using Krakenar.Client.Localization;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Search;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
public class ContentClientE2ETests : E2ETests
{
  public ContentClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Contents should be managed correctly through the API client.")]
  public async Task Given_Realm_When_Client_Then_Success()
  {
    await InitializeRealmAsync();

    KrakenarSettings.Realm = Realm.UniqueSlug;
    using HttpClient languageClient = new();
    LanguageClient languages = new(languageClient, KrakenarSettings);
    using HttpClient contentTypeClient = new();
    ContentTypeClient contentTypes = new(contentTypeClient, KrakenarSettings);
    using HttpClient contentClient = new();
    ContentClient contents = new(contentClient, KrakenarSettings);
    using HttpClient publishedContentClient = new();
    PublishedContentClient publishedContents = new(publishedContentClient, KrakenarSettings);

    LanguageDto english = await EnsureDefaultLanguageAsync(languages);

    Guid contentTypeId = Guid.Parse("82b2cff6-4fb1-4a48-8f9c-faaeba44f106");
    ContentTypeDto? contentType = await contentTypes.ReadAsync(contentTypeId, uniqueName: null, RequestOptions);
    if (contentType is null)
    {
      CreateOrReplaceContentTypePayload contentTypePayload = new("Item");
      CreateOrReplaceContentTypeResult contentTypeResult = await contentTypes.CreateOrReplaceAsync(contentTypePayload, contentTypeId, RequestOptions);
      Assert.True(contentTypeResult.Created);
      Assert.NotNull(contentTypeResult.ContentType);
      contentType = contentTypeResult.ContentType;
    }
    Assert.False(contentType.IsInvariant);

    Guid contentId = Guid.NewGuid();
    CreateOrReplaceContentPayload createPayload = new(contentTypeId.ToString(), contentId.ToString())
    {
      DisplayName = " Bag of Holding ",
      Description = "  A magic bag.  "
    };
    CreateOrReplaceContentResult createResult = await contents.CreateOrReplaceAsync(createPayload, contentId, RequestOptions);
    Assert.True(createResult.Created);
    ContentDto content = createResult.Content;
    Assert.Equal(contentId, content.Id);
    Assert.Equal(contentTypeId, content.ContentType.Id);
    Assert.Equal(createPayload.UniqueName, content.Invariant.UniqueName);
    Assert.Equal(createPayload.DisplayName.Trim(), content.Invariant.DisplayName);
    Assert.Equal(createPayload.Description.Trim(), content.Invariant.Description);
    Assert.Empty(content.Locales);

    SaveContentLocalePayload saveLocalePayload = new()
    {
      UniqueName = string.Join('_', contentId, "bag-of-holding"),
      DisplayName = " Bag of Holding ",
      Description = "  This bag has an interior space considerably larger than its outside dimensions, roughly 2 feet in diameter at the mouth and 4 feet deep. The bag can hold up to 500 pounds, not exceeding a volume of 64 cubic feet. The bag weighs 15 pounds, regardless of its contents. Retrieving an item from the bag requires an action.\n\nIf the bag is overloaded, pierced, or torn, it ruptures and is destroyed, and its contents are scattered in the Astral Plane. If the bag is turned inside out, its contents spill forth, unharmed, but the bag must be put right before it can be used again. Breathing creatures inside the bag can survive up to a number of minutes equal to 10 divided by the number of creatures (minimum 1 minute), after which time they begin to suffocate.\n\nPlacing a _bag of holding_ inside an extradimensional space created by a [handy haversack](https://www.dndbeyond.com/magic-items/4650-handy-haversack), [portable hole](https://www.dndbeyond.com/magic-items/4699-portable-hole), or similar item instantly destroys both items and opens a gate to the Astral Plane. The gate originates where the one item was placed inside the other. Any creature within 10 feet of the gate is sucked through it to a random location on the Astral Plane. The gate then closes. The gate is one-way only and can’t be reopened.  "
    };
    content = await contents.SaveLocaleAsync(contentId, english.Locale.Code, saveLocalePayload, RequestOptions);
    Assert.NotNull(content);
    Assert.Equal(contentId, content.Id);
    Assert.Equal(createPayload.UniqueName, content.Invariant.UniqueName);
    Assert.Equal(createPayload.DisplayName.Trim(), content.Invariant.DisplayName);
    Assert.Equal(createPayload.Description.Trim(), content.Invariant.Description);
    ContentLocaleDto locale = Assert.Single(content.Locales);
    Assert.Equal(english.Id, locale.Language?.Id);
    Assert.Equal(saveLocalePayload.UniqueName, locale.UniqueName);
    Assert.Equal(saveLocalePayload.DisplayName.Trim(), locale.DisplayName);
    Assert.Equal(saveLocalePayload.Description.Trim(), locale.Description);

    CreateOrReplaceContentPayload replacePayload = new(contentTypeId.ToString(), string.Join('_', "bag-of-holding", contentId))
    {
      DisplayName = createPayload.DisplayName,
      Description = createPayload.Description
    };
    CreateOrReplaceContentResult replaceResult = await contents.CreateOrReplaceAsync(replacePayload, contentId, RequestOptions);
    Assert.False(replaceResult.Created);
    content = replaceResult.Content;
    Assert.Equal(contentId, content.Id);
    Assert.Equal(replacePayload.UniqueName, content.Invariant.UniqueName);
    Assert.Equal(createPayload.DisplayName.Trim(), content.Invariant.DisplayName);
    Assert.Equal(createPayload.Description.Trim(), content.Invariant.Description);
    locale = Assert.Single(content.Locales);
    Assert.Equal(saveLocalePayload.UniqueName, locale.UniqueName);
    Assert.Equal(saveLocalePayload.DisplayName.Trim(), locale.DisplayName);
    Assert.Equal(saveLocalePayload.Description.Trim(), locale.Description);

    content = (await contents.ReadAsync(contentId, RequestOptions))!;
    Assert.NotNull(content);
    Assert.Equal(contentId, content.Id);

    Assert.NotNull(locale.Language);
    SearchContentLocalesPayload payload = new()
    {
      ContentTypeId = contentTypeId,
      LanguageId = locale.Language.Id,
      Ids = [contentId],
      Search = new TextSearch(["Bag"]),
      Limit = 1
    };
    SearchResults<ContentLocaleDto> results = await contents.SearchLocalesAsync(payload, RequestOptions);
    Assert.Equal(1, results.Total);
    locale = Assert.Single(results.Items);
    Assert.Equal(contentId, locale.Content?.Id);
    Assert.Equal(english.Id, locale.Language?.Id);

    content = await contents.PublishAsync(contentId, english.Locale.Code, RequestOptions);
    locale = Assert.Single(content.Locales);
    Assert.True(locale.IsPublished);
    Assert.NotNull(locale.PublishedVersion);
    Assert.NotNull(locale.PublishedOn);

    PublishedContentDto? published = await publishedContents.ReadAsync(contentId, key: null, CancellationToken.None);
    Assert.NotNull(published);
    Assert.Equal(contentId, published.Id);
    PublishedContentLocaleDto publishedLocale = Assert.Single(published.Locales);
    Assert.Equal(saveLocalePayload.UniqueName, publishedLocale.UniqueName);
    Assert.Equal(saveLocalePayload.DisplayName.Trim(), publishedLocale.DisplayName);

    published = await publishedContents.ReadAsync(id: null, new PublishedContentKey(contentType.UniqueName, saveLocalePayload.UniqueName, english.Locale.Code), CancellationToken.None);
    Assert.NotNull(published);
    Assert.Equal(contentId, published.Id);

    SearchPublishedContentsPayload searchPublished = new()
    {
      ContentTypeId = contentTypeId,
      LanguageId = english.Id,
      Ids = [contentId],
      Search = new TextSearch(["Bag"]),
      Limit = 1
    };
    SearchResults<PublishedContentLocaleDto> publishedResults = await publishedContents.SearchAsync(searchPublished, CancellationToken.None);
    Assert.Equal(1, publishedResults.Total);
    publishedLocale = Assert.Single(publishedResults.Items);
    Assert.Equal(contentId, publishedLocale.Content?.Id);

    content = await contents.UnpublishAsync(contentId, english.Locale.Code, RequestOptions);
    locale = Assert.Single(content.Locales);
    Assert.False(locale.IsPublished);
    Assert.Null(await publishedContents.ReadAsync(contentId, key: null, CancellationToken.None));

    content = await contents.DeleteAsync(contentId, english.Locale.Code, RequestOptions);
    Assert.Equal(contentId, content.Id);
    Assert.Empty(content.Locales);

    content = await contents.DeleteAsync(contentId, language: null, RequestOptions);
    Assert.NotNull(content);
    Assert.Equal(contentId, content.Id);
    Assert.Null(await contents.ReadAsync(contentId, RequestOptions));

    CreateOrReplaceContentPayload otherPayload = new(contentType.UniqueName, Guid.NewGuid().ToString())
    {
      DisplayName = " Portable Hole "
    };
    CreateOrReplaceContentResult otherResult = await contents.CreateOrReplaceAsync(otherPayload, id: null, RequestOptions);
    Assert.True(otherResult.Created);
    ContentDto other = otherResult.Content;
    Assert.Equal(otherPayload.UniqueName, other.Invariant.UniqueName);
    Assert.Equal(otherPayload.DisplayName.Trim(), other.Invariant.DisplayName);

    other = await contents.DeleteAsync(other.Id, language: null, RequestOptions);
    Assert.Equal(otherResult.Content.Id, other.Id);
    Assert.Null(await contents.ReadAsync(other.Id, RequestOptions));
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
