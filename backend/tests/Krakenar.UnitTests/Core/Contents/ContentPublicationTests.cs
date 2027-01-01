using Krakenar.Builders;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Localization;
using Logitar;

namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class ContentPublicationTests
{
  [Fact(DisplayName = "Status: new content should be unpublished.")]
  public void Given_NewContent_When_StatusQueried_Then_Unpublished()
  {
    (Content content, Language language) = CreateLocalizedContent();

    Assert.Null(content.GetInvariantStatus());
    Assert.Null(content.GetLocaleStatus(language));
    Assert.Null(content.GetLocaleStatus(language.Id));
    Assert.Null(content.GetStatus((Language?)null));
    Assert.Null(content.GetStatus((LanguageId?)null));
    Assert.Null(content.GetStatus(language));
    Assert.Null(content.GetStatus(language.Id));
    Assert.False(content.IsInvariantPublished());
    Assert.False(content.IsLocalePublished(language));
    Assert.False(content.IsLocalePublished(language.Id));
    Assert.False(content.IsPublished((Language?)null));
    Assert.False(content.IsPublished(language));
    Assert.False(content.IsPublished(language.Id));
  }

  [Fact(DisplayName = "GetLocaleStatus: it should return null when the locale is missing.")]
  public void Given_MissingLocale_When_GetLocaleStatus_Then_Null()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    LanguageId languageId = LanguageId.NewId(null);

    Assert.Null(content.GetLocaleStatus(languageId));
    Assert.Null(content.GetStatus(languageId));
    Assert.False(content.IsLocalePublished(languageId));
  }

  [Fact(DisplayName = "PublishInvariant: it should publish the invariant and raise ContentLocalePublished.")]
  public void Given_UnpublishedInvariant_When_PublishInvariant_Then_Latest()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.ClearChanges();
    DateTime publishedOn = new(2026, 12, 22, 9, 0, 0, DateTimeKind.Utc);

    content.PublishInvariant(publishedOn);

    Assert.Equal(ContentStatus.Latest, content.GetInvariantStatus());
    Assert.Equal(ContentStatus.Latest, content.GetStatus((LanguageId?)null));
    Assert.True(content.IsInvariantPublished());
    Assert.True(content.IsPublished((Language?)null));
    Assert.Equal(2, content.Version);
    Assert.Equal(publishedOn, content.UpdatedOn);
    ContentLocalePublished @event = Assert.IsType<ContentLocalePublished>(Assert.Single(content.Changes));
    Assert.Null(@event.LanguageId);
  }

  [Theory(DisplayName = "PublishInvariant: it should convert the provided publishedOn to UTC.")]
  [InlineData(DateTimeKind.Utc)]
  [InlineData(DateTimeKind.Local)]
  [InlineData(DateTimeKind.Unspecified)]
  public void Given_PublishedOnKind_When_PublishInvariant_Then_PublishedOnUtc(DateTimeKind kind)
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    DateTime publishedOn = DateTime.SpecifyKind(new DateTime(2026, 12, 22, 10, 0, 0), kind);

    content.PublishInvariant(publishedOn);

    Assert.Equal(publishedOn.AsUniversalTime(), content.UpdatedOn);
    Assert.Equal(DateTimeKind.Utc, content.UpdatedOn.Kind);
  }

  [Fact(DisplayName = "PublishInvariant: it should be a no-op when the invariant is already Latest.")]
  public void Given_LatestInvariant_When_PublishInvariant_Then_NoChanges()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.PublishInvariant();
    content.ClearChanges();

    content.PublishInvariant();

    Assert.Equal(ContentStatus.Latest, content.GetInvariantStatus());
    Assert.Equal(2, content.Version);
    Assert.Empty(content.Changes);
  }

  [Fact(DisplayName = "PublishLocale: it should publish an unpublished locale and raise ContentLocalePublished.")]
  public void Given_UnpublishedLocale_When_PublishLocale_Then_Latest()
  {
    (Content content, Language language) = CreateLocalizedContent();
    DateTime publishedOn = new(2026, 12, 22, 11, 0, 0, DateTimeKind.Utc);

    content.PublishLocale(language, publishedOn);

    Assert.Null(content.GetInvariantStatus());
    Assert.False(content.IsInvariantPublished());
    Assert.Equal(ContentStatus.Latest, content.GetLocaleStatus(language));
    Assert.Equal(ContentStatus.Latest, content.GetStatus(language.Id));
    Assert.True(content.IsLocalePublished(language));
    Assert.True(content.IsPublished(language.Id));
    ContentLocalePublished @event = Assert.IsType<ContentLocalePublished>(Assert.Single(content.Changes));
    Assert.Equal(language.Id, @event.LanguageId);
    Assert.Equal(publishedOn, content.UpdatedOn);
  }

  [Fact(DisplayName = "PublishLocale: it should accept a LanguageId.")]
  public void Given_LanguageId_When_PublishLocale_Then_Latest()
  {
    (Content content, Language language) = CreateLocalizedContent();

    content.PublishLocale(language.Id);

    Assert.Equal(ContentStatus.Latest, content.GetLocaleStatus(language.Id));
    Assert.True(content.IsLocalePublished(language.Id));
  }

  [Fact(DisplayName = "PublishLocale: it should republish a locale after it was unpublished.")]
  public void Given_UnpublishedAfterUnpublish_When_PublishLocale_Then_Latest()
  {
    (Content content, Language language) = CreateLocalizedContent();
    content.PublishLocale(language);
    content.UnpublishLocale(language);
    content.ClearChanges();

    content.PublishLocale(language);

    Assert.Equal(ContentStatus.Latest, content.GetLocaleStatus(language.Id));
    Assert.True(content.IsLocalePublished(language.Id));
    ContentLocalePublished @event = Assert.IsType<ContentLocalePublished>(Assert.Single(content.Changes));
    Assert.Equal(language.Id, @event.LanguageId);
  }

  [Fact(DisplayName = "PublishLocale: it should be a no-op when the locale is already Latest.")]
  public void Given_LatestLocale_When_PublishLocale_Then_NoChanges()
  {
    (Content content, Language language) = CreateLocalizedContent();
    content.PublishLocale(language);
    content.ClearChanges();
    long version = content.Version;

    content.PublishLocale(language);

    Assert.Equal(ContentStatus.Latest, content.GetLocaleStatus(language.Id));
    Assert.Equal(version, content.Version);
    Assert.Empty(content.Changes);
  }

  [Fact(DisplayName = "PublishLocale: it should throw ContentLocaleNotFoundException when the locale is missing.")]
  public void Given_MissingLocale_When_PublishLocale_Then_ContentLocaleNotFoundException()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    LanguageId languageId = LanguageId.NewId(null);

    ContentLocaleNotFoundException exception = Assert.Throws<ContentLocaleNotFoundException>(() => content.PublishLocale(languageId));

    Assert.Equal(content.EntityId, exception.Data["ContentId"]);
    Assert.Equal(languageId.EntityId, exception.Data["LanguageId"]);
    Assert.Equal("Language", exception.Data["PropertyName"]);
    Assert.False(content.IsLocalePublished(languageId));
  }

  [Fact(DisplayName = "Publish: it should publish the invariant and every locale.")]
  public void Given_UnpublishedContent_When_Publish_Then_AllLatest()
  {
    Language english = new(LanguageId.NewId(null), new Locale("en"));
    Language french = new(LanguageId.NewId(null), new Locale("fr"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithUniqueName("Home").Build();
    content.SetLocale(english, new ContentLocale(TestValues.UniqueName("Home")));
    content.SetLocale(french, new ContentLocale(TestValues.UniqueName("Accueil")));
    content.ClearChanges();

    content.Publish();

    Assert.Equal(ContentStatus.Latest, content.GetInvariantStatus());
    Assert.Equal(ContentStatus.Latest, content.GetLocaleStatus(english.Id));
    Assert.Equal(ContentStatus.Latest, content.GetLocaleStatus(french.Id));
    Assert.True(content.IsInvariantPublished());
    Assert.True(content.IsLocalePublished(english.Id));
    Assert.True(content.IsLocalePublished(french.Id));
    Assert.Equal(3, content.Changes.Count);
    Assert.Contains(content.Changes, change => change is ContentLocalePublished published && published.LanguageId is null);
    Assert.Contains(content.Changes, change => change is ContentLocalePublished published && Equals(published.LanguageId, english.Id));
    Assert.Contains(content.Changes, change => change is ContentLocalePublished published && Equals(published.LanguageId, french.Id));
  }

  [Fact(DisplayName = "Publish: it should skip locales that are already Latest.")]
  public void Given_SomeLatest_When_Publish_Then_OnlyOutdatedPublished()
  {
    (Content content, Language language) = CreateLocalizedContent();
    content.PublishInvariant();
    content.ClearChanges();

    content.Publish();

    Assert.Equal(ContentStatus.Latest, content.GetInvariantStatus());
    Assert.Equal(ContentStatus.Latest, content.GetLocaleStatus(language.Id));
    ContentLocalePublished @event = Assert.IsType<ContentLocalePublished>(Assert.Single(content.Changes));
    Assert.Equal(language.Id, @event.LanguageId);
  }

  [Fact(DisplayName = "SetInvariant: it should mark a Latest invariant as Published when the locale changes.")]
  public void Given_LatestInvariant_When_SetInvariant_Then_Published()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.PublishInvariant();
    content.ClearChanges();

    content.SetInvariant(new ContentLocale(TestValues.UniqueName("About"), new DisplayName("About")));

    Assert.Equal(ContentStatus.Published, content.GetInvariantStatus());
    Assert.True(content.IsInvariantPublished());
    Assert.IsType<ContentLocaleChanged>(Assert.Single(content.Changes));
  }

  [Fact(DisplayName = "SetInvariant: it should keep an unpublished invariant unpublished.")]
  public void Given_UnpublishedInvariant_When_SetInvariant_Then_StillUnpublished()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.ClearChanges();

    content.SetInvariant(new ContentLocale(TestValues.UniqueName("About")));

    Assert.Null(content.GetInvariantStatus());
    Assert.False(content.IsInvariantPublished());
  }

  [Fact(DisplayName = "SetInvariant: it should keep Latest when the locale is equal.")]
  public void Given_LatestInvariant_When_SetEqualInvariant_Then_StillLatest()
  {
    ContentLocale locale = new(TestValues.UniqueName("Home"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    Content content = new(ContentId.NewId(null), contentType, locale);
    content.PublishInvariant();
    content.ClearChanges();

    content.SetInvariant(new ContentLocale(TestValues.UniqueName("Home")));

    Assert.Equal(ContentStatus.Latest, content.GetInvariantStatus());
    Assert.Empty(content.Changes);
  }

  [Fact(DisplayName = "SetLocale: it should mark a Latest locale as Published when the locale changes.")]
  public void Given_LatestLocale_When_SetLocale_Then_Published()
  {
    (Content content, Language language) = CreateLocalizedContent();
    content.PublishLocale(language);
    content.ClearChanges();

    content.SetLocale(language, new ContentLocale(TestValues.UniqueName("About")));

    Assert.Equal(ContentStatus.Published, content.GetLocaleStatus(language.Id));
    Assert.True(content.IsLocalePublished(language.Id));
    Assert.IsType<ContentLocaleChanged>(Assert.Single(content.Changes));
  }

  [Fact(DisplayName = "SetLocale: it should keep an unpublished locale unpublished.")]
  public void Given_UnpublishedLocale_When_SetLocale_Then_StillUnpublished()
  {
    (Content content, Language language) = CreateLocalizedContent();

    content.SetLocale(language, new ContentLocale(TestValues.UniqueName("About")));

    Assert.Null(content.GetLocaleStatus(language.Id));
    Assert.False(content.IsLocalePublished(language.Id));
  }

  [Fact(DisplayName = "SetLocale: it should keep Latest when the locale is equal.")]
  public void Given_LatestLocale_When_SetEqualLocale_Then_StillLatest()
  {
    (Content content, Language language) = CreateLocalizedContent();
    content.PublishLocale(language);
    content.ClearChanges();
    ContentLocale current = content.FindLocale(language.Id);

    content.SetLocale(language, new ContentLocale(current.UniqueName, current.DisplayName, current.Description, current.FieldValues));

    Assert.Equal(ContentStatus.Latest, content.GetLocaleStatus(language.Id));
    Assert.Empty(content.Changes);
  }

  [Fact(DisplayName = "SetLocale: it should not affect another locale status.")]
  public void Given_TwoLocales_When_SetOneLocale_Then_OtherStatusUnchanged()
  {
    Language english = new(LanguageId.NewId(null), new Locale("en"));
    Language french = new(LanguageId.NewId(null), new Locale("fr"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithUniqueName("Home").Build();
    content.SetLocale(english, new ContentLocale(TestValues.UniqueName("Home")));
    content.SetLocale(french, new ContentLocale(TestValues.UniqueName("Accueil")));
    content.Publish();
    content.ClearChanges();

    content.SetLocale(english, new ContentLocale(TestValues.UniqueName("About")));

    Assert.Equal(ContentStatus.Published, content.GetLocaleStatus(english.Id));
    Assert.Equal(ContentStatus.Latest, content.GetLocaleStatus(french.Id));
    Assert.Equal(ContentStatus.Latest, content.GetInvariantStatus());
  }

  [Fact(DisplayName = "PublishInvariant: it should republish an older published invariant as Latest.")]
  public void Given_PublishedInvariant_When_PublishInvariant_Then_Latest()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.PublishInvariant();
    content.SetInvariant(new ContentLocale(TestValues.UniqueName("About")));
    content.ClearChanges();

    content.PublishInvariant();

    Assert.Equal(ContentStatus.Latest, content.GetInvariantStatus());
    ContentLocalePublished @event = Assert.IsType<ContentLocalePublished>(Assert.Single(content.Changes));
    Assert.Null(@event.LanguageId);
  }

  [Fact(DisplayName = "PublishLocale: it should republish an older published locale as Latest.")]
  public void Given_PublishedLocale_When_PublishLocale_Then_Latest()
  {
    (Content content, Language language) = CreateLocalizedContent();
    content.PublishLocale(language);
    content.SetLocale(language, new ContentLocale(TestValues.UniqueName("About")));
    content.ClearChanges();

    content.PublishLocale(language);

    Assert.Equal(ContentStatus.Latest, content.GetLocaleStatus(language.Id));
    ContentLocalePublished @event = Assert.IsType<ContentLocalePublished>(Assert.Single(content.Changes));
    Assert.Equal(language.Id, @event.LanguageId);
  }

  [Fact(DisplayName = "UnpublishInvariant: it should unpublish a Latest invariant.")]
  public void Given_LatestInvariant_When_UnpublishInvariant_Then_Unpublished()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.PublishInvariant();
    content.ClearChanges();
    DateTime unpublishedOn = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

    content.UnpublishInvariant(unpublishedOn);

    Assert.Null(content.GetInvariantStatus());
    Assert.False(content.IsInvariantPublished());
    Assert.Equal(unpublishedOn, content.UpdatedOn);
    ContentLocaleUnpublished @event = Assert.IsType<ContentLocaleUnpublished>(Assert.Single(content.Changes));
    Assert.Null(@event.LanguageId);
  }

  [Fact(DisplayName = "UnpublishInvariant: it should unpublish an older published invariant.")]
  public void Given_PublishedInvariant_When_UnpublishInvariant_Then_Unpublished()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.PublishInvariant();
    content.SetInvariant(new ContentLocale(TestValues.UniqueName("About")));
    content.ClearChanges();

    content.UnpublishInvariant();

    Assert.Null(content.GetInvariantStatus());
    Assert.False(content.IsInvariantPublished());
  }

  [Fact(DisplayName = "UnpublishInvariant: it should be a no-op when the invariant is unpublished.")]
  public void Given_UnpublishedInvariant_When_UnpublishInvariant_Then_NoChanges()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.ClearChanges();

    content.UnpublishInvariant();

    Assert.Null(content.GetInvariantStatus());
    Assert.Equal(1, content.Version);
    Assert.Empty(content.Changes);
  }

  [Fact(DisplayName = "UnpublishLocale: it should unpublish a Latest locale.")]
  public void Given_LatestLocale_When_UnpublishLocale_Then_Unpublished()
  {
    (Content content, Language language) = CreateLocalizedContent();
    content.PublishLocale(language);
    content.ClearChanges();

    content.UnpublishLocale(language);

    Assert.Null(content.GetLocaleStatus(language));
    Assert.False(content.IsLocalePublished(language));
    ContentLocaleUnpublished @event = Assert.IsType<ContentLocaleUnpublished>(Assert.Single(content.Changes));
    Assert.Equal(language.Id, @event.LanguageId);
  }

  [Fact(DisplayName = "UnpublishLocale: it should unpublish an older published locale.")]
  public void Given_PublishedLocale_When_UnpublishLocale_Then_Unpublished()
  {
    (Content content, Language language) = CreateLocalizedContent();
    content.PublishLocale(language);
    content.SetLocale(language, new ContentLocale(TestValues.UniqueName("About")));
    content.ClearChanges();

    content.UnpublishLocale(language.Id);

    Assert.Null(content.GetLocaleStatus(language.Id));
    Assert.False(content.IsLocalePublished(language.Id));
  }

  [Fact(DisplayName = "UnpublishLocale: it should be a no-op when the locale is unpublished.")]
  public void Given_UnpublishedLocale_When_UnpublishLocale_Then_NoChanges()
  {
    (Content content, Language language) = CreateLocalizedContent();
    long version = content.Version;

    content.UnpublishLocale(language);

    Assert.Null(content.GetLocaleStatus(language.Id));
    Assert.Equal(version, content.Version);
    Assert.Empty(content.Changes);
  }

  [Fact(DisplayName = "UnpublishLocale: it should throw ContentLocaleNotFoundException when the locale is missing.")]
  public void Given_MissingLocale_When_UnpublishLocale_Then_ContentLocaleNotFoundException()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.ClearChanges();
    LanguageId languageId = LanguageId.NewId(null);

    ContentLocaleNotFoundException exception = Assert.Throws<ContentLocaleNotFoundException>(() => content.UnpublishLocale(languageId));

    Assert.Equal(content.EntityId, exception.Data["ContentId"]);
    Assert.Equal(languageId.EntityId, exception.Data["LanguageId"]);
    Assert.Equal("Language", exception.Data["PropertyName"]);
    Assert.Equal(1, content.Version);
    Assert.Empty(content.Changes);
  }

  [Fact(DisplayName = "Unpublish: it should unpublish the invariant and every published locale.")]
  public void Given_PublishedContent_When_Unpublish_Then_AllUnpublished()
  {
    (Content content, Language language) = CreateLocalizedContent();
    content.Publish();
    content.ClearChanges();

    content.Unpublish();

    Assert.Null(content.GetInvariantStatus());
    Assert.Null(content.GetLocaleStatus(language.Id));
    Assert.False(content.IsInvariantPublished());
    Assert.False(content.IsLocalePublished(language.Id));
    Assert.Equal(2, content.Changes.Count);
  }

  [Fact(DisplayName = "Unpublish: it should skip unpublished locales.")]
  public void Given_PartialPublish_When_Unpublish_Then_OnlyPublishedUnpublished()
  {
    (Content content, Language language) = CreateLocalizedContent();
    content.PublishInvariant();
    content.ClearChanges();

    content.Unpublish();

    Assert.Null(content.GetInvariantStatus());
    Assert.Null(content.GetLocaleStatus(language.Id));
    ContentLocaleUnpublished @event = Assert.IsType<ContentLocaleUnpublished>(Assert.Single(content.Changes));
    Assert.Null(@event.LanguageId);
  }

  [Fact(DisplayName = "RemoveLocale: it should clear the published status of the removed locale.")]
  public void Given_PublishedLocale_When_RemoveLocale_Then_StatusCleared()
  {
    (Content content, Language language) = CreateLocalizedContent();
    content.PublishLocale(language);
    content.ClearChanges();

    content.RemoveLocale(language);

    Assert.False(content.HasLocale(language.Id));
    Assert.Null(content.GetLocaleStatus(language.Id));
    Assert.False(content.IsLocalePublished(language.Id));
  }

  [Fact(DisplayName = "LoadFromChanges: it should restore publication statuses from events.")]
  public void Given_PublicationEvents_When_LoadFromChanges_Then_StatusesRestored()
  {
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content original = new ContentBuilder()
      .WithContentType(contentType)
      .WithLanguage(language)
      .WithUniqueName("Home")
      .Build();
    original.Publish();
    original.SetInvariant(new ContentLocale(TestValues.UniqueName("About")));
    original.UnpublishLocale(language);

    Content restored = new();
    restored.LoadFromChanges(original.Id.StreamId, original.Changes);

    Assert.Equal(ContentStatus.Published, restored.GetInvariantStatus());
    Assert.Null(restored.GetLocaleStatus(language.Id));
    Assert.True(restored.IsInvariantPublished());
    Assert.False(restored.IsLocalePublished(language.Id));
    Assert.Equal(original.Version, restored.Version);
  }

  private static (Content Content, Language Language) CreateLocalizedContent()
  {
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder()
      .WithContentType(contentType)
      .WithLanguage(language)
      .WithUniqueName("Home")
      .Build();
    content.ClearChanges();
    return (content, language);
  }
}
