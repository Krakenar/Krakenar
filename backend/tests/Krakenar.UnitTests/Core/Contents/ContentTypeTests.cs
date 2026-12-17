using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Realms;

namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class ContentTypeTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "Constructor: it should create a content type and raise ContentTypeCreated.")]
  public void Given_ValidArguments_When_Constructed_Then_ContentTypeCreated()
  {
    Realm realm = new RealmBuilder().Build();
    Guid id = _faker.Random.Guid();
    DateTime createdOn = new(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);
    ContentType contentType = new ContentTypeBuilder()
      .WithUniqueName("  BlogArticle  ")
      .WithRealm(realm)
      .WithId(id)
      .WithCreatedOn(createdOn)
      .Build();

    Assert.Equal("BlogArticle", contentType.UniqueName.Value);
    Assert.False(contentType.IsInvariant);
    Assert.Null(contentType.DisplayName);
    Assert.Null(contentType.Description);
    Assert.Equal(id, contentType.EntityId);
    Assert.Equal(realm.Id, contentType.RealmId);
    Assert.Equal(1, contentType.Version);
    Assert.False(contentType.IsDeleted);
    Assert.Equal(createdOn, contentType.CreatedOn);
    Assert.Equal(createdOn, contentType.UpdatedOn);

    EntityKey entityKey = contentType.GetEntityKey();
    Assert.Equal(ContentType.EntityType, entityKey.Type);
    Assert.Equal(id, entityKey.Id);
    Assert.Equal(realm.Id, entityKey.RealmId);

    ContentTypeCreated @event = Assert.IsType<ContentTypeCreated>(Assert.Single(contentType.Changes));
    Assert.Equal("BlogArticle", @event.UniqueName.Value);
    Assert.False(@event.IsInvariant);
  }

  [Fact(DisplayName = "Constructor: it should create an invariant content type.")]
  public void Given_IsInvariant_When_Constructed_Then_IsInvariantTrue()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Settings").WithIsInvariant().Build();

    Assert.True(contentType.IsInvariant);
    ContentTypeCreated @event = Assert.IsType<ContentTypeCreated>(Assert.Single(contentType.Changes));
    Assert.True(@event.IsInvariant);
  }

  [Fact(DisplayName = "Constructor: it should allow creating a content type without a realm.")]
  public void Given_NoRealm_When_Constructed_Then_RealmIdIsNull()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();

    Assert.NotEqual(Guid.Empty, contentType.EntityId);
    Assert.Null(contentType.RealmId);
    Assert.Null(contentType.GetEntityKey().RealmId);
  }

  [Fact(DisplayName = "UniqueName: it should throw InvalidOperationException when not initialized.")]
  public void Given_NotInitialized_When_UniqueName_Then_InvalidOperationException()
  {
    ContentType contentType = new();

    Assert.Throws<InvalidOperationException>(() => contentType.UniqueName);
  }

  [Fact(DisplayName = "Delete: it should delete the content type and raise ContentTypeDeleted.")]
  public void Given_NotDeleted_When_Delete_Then_Deleted()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    contentType.ClearChanges();
    DateTime deletedOn = new(2026, 12, 17, 13, 0, 0, DateTimeKind.Utc);

    contentType.Delete(deletedOn);

    Assert.True(contentType.IsDeleted);
    Assert.Equal(2, contentType.Version);
    Assert.Equal(deletedOn, contentType.UpdatedOn);
    Assert.IsType<ContentTypeDeleted>(Assert.Single(contentType.Changes));
  }

  [Fact(DisplayName = "Delete: it should be a no-op when the content type is already deleted.")]
  public void Given_AlreadyDeleted_When_Delete_Then_NoChanges()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    contentType.Delete();
    contentType.ClearChanges();

    contentType.Delete();

    Assert.True(contentType.IsDeleted);
    Assert.Equal(2, contentType.Version);
    Assert.Empty(contentType.Changes);
  }

  [Fact(DisplayName = "SetUniqueName: it should update the unique name and raise ContentTypeUniqueNameChanged.")]
  public void Given_DifferentUniqueName_When_SetUniqueName_Then_Updated()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    contentType.ClearChanges();

    contentType.SetUniqueName(TestValues.UniqueName("Article"));

    Assert.Equal("Article", contentType.UniqueName.Value);
    Assert.Equal(2, contentType.Version);
    ContentTypeUniqueNameChanged @event = Assert.IsType<ContentTypeUniqueNameChanged>(Assert.Single(contentType.Changes));
    Assert.Equal("Article", @event.UniqueName.Value);
  }

  [Fact(DisplayName = "SetUniqueName: it should ignore an equal unique name.")]
  public void Given_EqualUniqueName_When_SetUniqueName_Then_NoChanges()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    contentType.ClearChanges();

    contentType.SetUniqueName(TestValues.UniqueName("  Page  "));

    Assert.Equal(1, contentType.Version);
    Assert.Empty(contentType.Changes);
  }

  [Fact(DisplayName = "Update: it should update IsInvariant, display name and description.")]
  public void Given_Changes_When_Update_Then_Updated()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    contentType.ClearChanges();

    contentType.Update(
      isInvariant: true,
      new Optional<DisplayName>(new DisplayName("Page")),
      new Optional<Description>(new Description("A web page.")));

    Assert.True(contentType.IsInvariant);
    Assert.Equal("Page", contentType.DisplayName?.Value);
    Assert.Equal("A web page.", contentType.Description?.Value);
    Assert.Equal(2, contentType.Version);
    ContentTypeUpdated @event = Assert.IsType<ContentTypeUpdated>(Assert.Single(contentType.Changes));
    Assert.True(@event.IsInvariant);
    Assert.NotNull(@event.DisplayName);
    Assert.NotNull(@event.Description);
  }

  [Fact(DisplayName = "Update: it should only change IsInvariant when only IsInvariant is provided.")]
  public void Given_OnlyIsInvariant_When_Update_Then_OnlyIsInvariantChanged()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithDisplayName("Page").Build();
    contentType.ClearChanges();

    contentType.Update(isInvariant: true, displayName: null, description: null);

    Assert.True(contentType.IsInvariant);
    Assert.Equal("Page", contentType.DisplayName?.Value);
    ContentTypeUpdated @event = Assert.IsType<ContentTypeUpdated>(Assert.Single(contentType.Changes));
    Assert.True(@event.IsInvariant);
    Assert.Null(@event.DisplayName);
    Assert.Null(@event.Description);
  }

  [Fact(DisplayName = "Update: it should switch an invariant content type back to variant.")]
  public void Given_Invariant_When_UpdateToFalse_Then_Variant()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    contentType.ClearChanges();

    contentType.Update(isInvariant: false, displayName: null, description: null);

    Assert.False(contentType.IsInvariant);
    ContentTypeUpdated @event = Assert.IsType<ContentTypeUpdated>(Assert.Single(contentType.Changes));
    Assert.False(@event.IsInvariant);
  }

  [Fact(DisplayName = "Update: it should clear display name and description with null values.")]
  public void Given_NullValues_When_Update_Then_Cleared()
  {
    ContentType contentType = new ContentTypeBuilder()
      .WithUniqueName("Page")
      .WithDisplayName("Page")
      .WithDescription("A web page.")
      .Build();
    contentType.ClearChanges();

    contentType.Update(
      isInvariant: null,
      new Optional<DisplayName>(null),
      new Optional<Description>(null));

    Assert.Null(contentType.DisplayName);
    Assert.Null(contentType.Description);
    Assert.IsType<ContentTypeUpdated>(Assert.Single(contentType.Changes));
  }

  [Fact(DisplayName = "Update: it should be a no-op when no values change.")]
  public void Given_NoChanges_When_Update_Then_NoEventRaised()
  {
    ContentType contentType = new ContentTypeBuilder()
      .WithUniqueName("Page")
      .WithIsInvariant()
      .WithDisplayName("Page")
      .WithDescription("Desc")
      .Build();
    contentType.ClearChanges();

    contentType.Update(null, null, null);
    contentType.Update(
      isInvariant: true,
      new Optional<DisplayName>(new DisplayName("Page")),
      new Optional<Description>(new Description("Desc")));

    Assert.Empty(contentType.Changes);
  }

  [Fact(DisplayName = "ToString: it should use DisplayName when set, otherwise UniqueName.")]
  public void Given_ContentType_When_ToString_Then_FormattedString()
  {
    ContentType withoutDisplayName = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Assert.StartsWith("Page | ", withoutDisplayName.ToString());

    ContentType withDisplayName = new ContentTypeBuilder().WithUniqueName("Page").WithDisplayName("Web Page").Build();
    Assert.StartsWith("Web Page | ", withDisplayName.ToString());
  }
}
