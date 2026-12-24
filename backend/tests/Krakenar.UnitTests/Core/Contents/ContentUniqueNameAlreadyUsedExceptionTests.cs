using Krakenar.Builders;
using Krakenar.Core.Localization;
using Krakenar.Core.Realms;

namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class ContentUniqueNameAlreadyUsedExceptionTests
{
  [Fact(DisplayName = "ctor: it should store conflict data for an invariant locale.")]
  public void Given_InvariantConflict_When_Constructed_Then_DataSet()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    ContentId conflictId = ContentId.NewId(null);
    UniqueName uniqueName = TestValues.UniqueName("Home");

    ContentUniqueNameAlreadyUsedException exception = new(content, ContentStatus.Latest, languageId: null, conflictId, uniqueName);

    Assert.Equal(content.EntityId, exception.Data["ContentId"]);
    Assert.Equal(content.ContentTypeId.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal(ContentStatus.Latest, exception.Data["ContentStatus"]);
    Assert.Null(exception.Data["LanguageId"]);
    Assert.Equal(conflictId.EntityId, exception.Data["ConflictId"]);
    Assert.Equal("Home", exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(ContentLocale.UniqueName), exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "ctor: it should store the language identifier when present.")]
  public void Given_LanguageConflict_When_Constructed_Then_LanguageIdSet()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    LanguageId languageId = LanguageId.NewId(null);
    ContentId conflictId = ContentId.NewId(null);

    ContentUniqueNameAlreadyUsedException exception = new(content, ContentStatus.Latest, languageId, conflictId, TestValues.UniqueName("Home"));

    Assert.Equal(languageId.EntityId, exception.Data["LanguageId"]);
    Assert.Equal(ContentStatus.Latest, exception.Data["ContentStatus"]);
  }

  [Fact(DisplayName = "ctor: it should store Published status when the published unique name conflicts.")]
  public void Given_PublishedConflict_When_Constructed_Then_ContentStatusPublished()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    ContentId conflictId = ContentId.NewId(null);

    ContentUniqueNameAlreadyUsedException exception = new(content, ContentStatus.Published, languageId: null, conflictId, TestValues.UniqueName("Home"));

    Assert.Equal(ContentStatus.Published, exception.Data["ContentStatus"]);
    Assert.Equal("Home", exception.Data["AttemptedValue"]);
  }

  [Fact(DisplayName = "ctor: it should throw RealmMismatchException when content and conflict belong to different realms.")]
  public void Given_RealmMismatch_When_Constructed_Then_RealmMismatchException()
  {
    Realm contentRealm = new RealmBuilder().Build();
    Realm conflictRealm = new RealmBuilder().Build();
    ContentType contentType = new ContentTypeBuilder().WithRealm(contentRealm).WithUniqueName("Page").WithIsInvariant().Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithUniqueName("Home").Build();
    ContentId conflictId = ContentId.NewId(conflictRealm.Id);

    Assert.Throws<RealmMismatchException>(
      () => new ContentUniqueNameAlreadyUsedException(content, ContentStatus.Latest, languageId: null, conflictId, TestValues.UniqueName("Home")));
  }
}
