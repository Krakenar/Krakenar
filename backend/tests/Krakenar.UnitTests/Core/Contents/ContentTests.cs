using Bogus;
using Krakenar.Builders;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Localization;
using Krakenar.Core.Realms;
using Logitar;

namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class ContentTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "Constructor: it should create content and raise ContentCreated.")]
  public void Given_ValidArguments_When_Constructed_Then_ContentCreated()
  {
    Realm realm = new RealmBuilder().Build();
    ContentType contentType = new ContentTypeBuilder().WithRealm(realm).WithUniqueName("Page").WithIsInvariant().Build();
    Guid id = _faker.Random.Guid();
    DateTime createdOn = new(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

    Content content = new ContentBuilder()
      .WithContentType(contentType)
      .WithId(id)
      .WithUniqueName("  Home  ")
      .WithDisplayName("Home Page")
      .WithDescription("The home page.")
      .WithCreatedOn(createdOn)
      .Build();

    Assert.Equal(id, content.EntityId);
    Assert.Equal(realm.Id, content.RealmId);
    Assert.Equal(contentType.Id, content.ContentTypeId);
    Assert.Equal("Home", content.Invariant.UniqueName.Value);
    Assert.Equal("Home Page", content.Invariant.DisplayName?.Value);
    Assert.Equal("The home page.", content.Invariant.Description?.Value);
    Assert.Empty(content.Locales);
    Assert.Equal(1, content.Version);
    Assert.False(content.IsDeleted);
    Assert.Equal(createdOn, content.CreatedOn);
    Assert.Equal(createdOn, content.UpdatedOn);

    EntityKey entityKey = content.GetEntityKey();
    Assert.Equal(Content.EntityType, entityKey.Type);
    Assert.Equal(id, entityKey.Id);
    Assert.Equal(realm.Id, entityKey.RealmId);

    ContentCreated @event = Assert.IsType<ContentCreated>(Assert.Single(content.Changes));
    Assert.Equal(contentType.Id, @event.ContentTypeId);
    Assert.Equal("Home", @event.Invariant.UniqueName.Value);
  }

  [Fact(DisplayName = "Constructor: it should allow creating content without a realm.")]
  public void Given_NoRealm_When_Constructed_Then_RealmIdIsNull()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();

    Assert.NotEqual(Guid.Empty, content.EntityId);
    Assert.Null(content.RealmId);
    Assert.Null(content.GetEntityKey().RealmId);
  }

  [Fact(DisplayName = "Constructor: it should throw RealmMismatchException when the content type belongs to another realm.")]
  public void Given_DifferentRealmContentType_When_Constructed_Then_RealmMismatchException()
  {
    Realm contentRealm = new RealmBuilder().Build();
    Realm contentTypeRealm = new RealmBuilder().Build();
    ContentType contentType = new ContentTypeBuilder().WithRealm(contentTypeRealm).WithUniqueName("Page").WithIsInvariant().Build();
    ContentId contentId = new(contentRealm.Id, Guid.NewGuid());
    ContentLocale locale = new(TestValues.UniqueName("Home"));

    Assert.Throws<RealmMismatchException>(() => new Content(contentId, contentType, locale));
  }

  [Theory(DisplayName = "Constructor: it should convert the provided createdOn to UTC.")]
  [InlineData(DateTimeKind.Utc)]
  [InlineData(DateTimeKind.Local)]
  [InlineData(DateTimeKind.Unspecified)]
  public void Given_CreatedOnKind_When_Constructed_Then_CreatedOnUtc(DateTimeKind kind)
  {
    DateTime createdOn = DateTime.SpecifyKind(new DateTime(2026, 12, 20, 10, 0, 0), kind);
    Content content = new ContentBuilder().WithUniqueName("Home").WithCreatedOn(createdOn).Build();

    Assert.Equal(createdOn.AsUniversalTime(), content.CreatedOn);
    Assert.Equal(DateTimeKind.Utc, content.CreatedOn.Kind);
    Assert.Equal(content.CreatedOn, content.UpdatedOn);
  }

  [Fact(DisplayName = "Invariant: it should throw InvalidOperationException when not initialized.")]
  public void Given_NotInitialized_When_Invariant_Then_InvalidOperationException()
  {
    Content content = new();

    Assert.Throws<InvalidOperationException>(() => content.Invariant);
  }

  [Fact(DisplayName = "HasLocale: it should return false when the locale is missing.")]
  public void Given_MissingLocale_When_HasLocale_Then_False()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();

    Assert.False(content.HasLocale(LanguageId.NewId(null)));
    Assert.Null(content.TryGetLocale(LanguageId.NewId(null)));
  }

  [Fact(DisplayName = "Delete: it should delete the content and raise ContentDeleted.")]
  public void Given_NotDeleted_When_Delete_Then_Deleted()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.ClearChanges();
    DateTime deletedOn = new(2026, 12, 18, 13, 0, 0, DateTimeKind.Utc);

    content.Delete(deletedOn);

    Assert.True(content.IsDeleted);
    Assert.Equal(2, content.Version);
    Assert.Equal(deletedOn, content.UpdatedOn);
    Assert.IsType<ContentDeleted>(Assert.Single(content.Changes));
  }

  [Fact(DisplayName = "Delete: it should be a no-op when the content is already deleted.")]
  public void Given_AlreadyDeleted_When_Delete_Then_NoChanges()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.Delete();
    content.ClearChanges();

    content.Delete();

    Assert.True(content.IsDeleted);
    Assert.Equal(2, content.Version);
    Assert.Empty(content.Changes);
  }

  [Fact(DisplayName = "SetInvariant: it should update the invariant and raise ContentLocaleChanged.")]
  public void Given_DifferentLocale_When_SetInvariant_Then_Updated()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.ClearChanges();
    ContentLocale locale = new(TestValues.UniqueName("HomePage"), new DisplayName("Home"));

    content.SetInvariant(locale);

    Assert.Equal(locale, content.Invariant);
    Assert.Equal(2, content.Version);
    ContentLocaleChanged @event = Assert.IsType<ContentLocaleChanged>(Assert.Single(content.Changes));
    Assert.Null(@event.LanguageId);
    Assert.Equal(locale, @event.Locale);
  }

  [Fact(DisplayName = "SetInvariant: it should ignore an equal locale.")]
  public void Given_EqualLocale_When_SetInvariant_Then_NoChanges()
  {
    ContentLocale locale = new(TestValues.UniqueName("Home"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    Content content = new(ContentId.NewId(null), contentType, locale);
    content.ClearChanges();

    content.SetInvariant(new ContentLocale(TestValues.UniqueName("Home")));

    Assert.Equal(1, content.Version);
    Assert.Empty(content.Changes);
  }

  [Fact(DisplayName = "SetLocale: it should add a locale and raise ContentLocaleChanged.")]
  public void Given_NewLanguage_When_SetLocale_Then_LocaleAdded()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithUniqueName("Home").Build();
    content.ClearChanges();
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentLocale locale = new(TestValues.UniqueName("Home"), new DisplayName("Home"));

    content.SetLocale(language, locale);

    Assert.True(content.HasLocale(language.Id));
    Assert.Equal(locale, content.FindLocale(language.Id));
    Assert.Equal(2, content.Version);
    ContentLocaleChanged @event = Assert.IsType<ContentLocaleChanged>(Assert.Single(content.Changes));
    Assert.Equal(language.Id, @event.LanguageId);
    Assert.Equal(locale, @event.Locale);
  }

  [Fact(DisplayName = "SetLocale: it should update an existing locale when values differ.")]
  public void Given_ExistingLocale_When_SetLocale_Then_Updated()
  {
    Language language = new(LanguageId.NewId(null), new Locale("fr"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder()
      .WithContentType(contentType)
      .WithLanguage(language)
      .WithUniqueName("Home")
      .Build();
    content.ClearChanges();
    ContentLocale locale = new(TestValues.UniqueName("Accueil"), new DisplayName("Accueil"));

    content.SetLocale(language, locale);

    Assert.Equal(locale, content.FindLocale(language.Id));
    ContentLocaleChanged @event = Assert.IsType<ContentLocaleChanged>(Assert.Single(content.Changes));
    Assert.Equal(language.Id, @event.LanguageId);
  }

  [Fact(DisplayName = "SetLocale: it should ignore an equal locale.")]
  public void Given_EqualLocale_When_SetLocale_Then_NoChanges()
  {
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentLocale locale = new(TestValues.UniqueName("Home"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new(ContentId.NewId(null), contentType, locale);
    content.SetLocale(language, locale);
    content.ClearChanges();

    content.SetLocale(language, new ContentLocale(TestValues.UniqueName("Home")));

    Assert.Equal(2, content.Version);
    Assert.Empty(content.Changes);
  }

  [Fact(DisplayName = "SetLocale: it should accept a LanguageId in the same realm.")]
  public void Given_LanguageId_When_SetLocale_Then_LocaleAdded()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithUniqueName("Home").Build();
    content.ClearChanges();
    LanguageId languageId = LanguageId.NewId(null);
    ContentLocale locale = new(TestValues.UniqueName("Home"));

    content.SetLocale(languageId, locale);

    Assert.True(content.HasLocale(languageId));
    Assert.Equal(locale, content.FindLocale(languageId));
  }

  [Fact(DisplayName = "SetLocale: it should throw RealmMismatchException when the language belongs to another realm.")]
  public void Given_DifferentRealmLanguage_When_SetLocale_Then_RealmMismatchException()
  {
    Realm contentRealm = new RealmBuilder().Build();
    Realm languageRealm = new RealmBuilder().Build();
    ContentType contentType = new ContentTypeBuilder().WithRealm(contentRealm).WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithUniqueName("Home").Build();
    Language language = new(LanguageId.NewId(languageRealm.Id), new Locale("en"));

    Assert.Throws<RealmMismatchException>(() => content.SetLocale(language, new ContentLocale(TestValues.UniqueName("Home"))));
  }

  [Fact(DisplayName = "RemoveLocale: it should remove a locale and raise ContentLocaleRemoved.")]
  public void Given_ExistingLocale_When_RemoveLocale_Then_Removed()
  {
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder()
      .WithContentType(contentType)
      .WithLanguage(language)
      .WithUniqueName("Home")
      .Build();
    content.ClearChanges();

    content.RemoveLocale(language);

    Assert.False(content.HasLocale(language.Id));
    Assert.Null(content.TryGetLocale(language.Id));
    ContentLocaleRemoved @event = Assert.IsType<ContentLocaleRemoved>(Assert.Single(content.Changes));
    Assert.Equal(language.Id, @event.LanguageId);
  }

  [Fact(DisplayName = "RemoveLocale: it should throw ContentLocaleNotFoundException when the locale is missing.")]
  public void Given_MissingLocale_When_RemoveLocale_Then_ContentLocaleNotFoundException()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    LanguageId languageId = LanguageId.NewId(null);

    var exception = Assert.Throws<ContentLocaleNotFoundException>(() => content.RemoveLocale(languageId));

    Assert.Equal(content.EntityId, exception.Data["ContentId"]);
    Assert.Equal(languageId.EntityId, exception.Data["LanguageId"]);
    Assert.Equal("Language", exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "FindLocale: it should throw InvalidOperationException when the locale is missing.")]
  public void Given_MissingLocale_When_FindLocale_Then_InvalidOperationException()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();

    Assert.Throws<InvalidOperationException>(() => content.FindLocale(LanguageId.NewId(null)));
  }

  [Fact(DisplayName = "ToString: it should prefer the display name when present.")]
  public void Given_DisplayName_When_ToString_Then_UsesDisplayName()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").WithDisplayName("Home Page").Build();

    Assert.StartsWith("Home Page |", content.ToString());
  }

  [Fact(DisplayName = "ToString: it should fall back to the unique name when display name is missing.")]
  public void Given_NoDisplayName_When_ToString_Then_UsesUniqueName()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();

    Assert.StartsWith("Home |", content.ToString());
  }
}
