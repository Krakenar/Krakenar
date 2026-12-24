using Krakenar.Builders;
using Krakenar.Core.Realms;

namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class ContentTypeCannotBeChangedExceptionTests
{
  [Fact(DisplayName = "ctor: it should store the content and content type identities.")]
  public void Given_ContentAndContentType_When_Constructed_Then_DataSet()
  {
    Realm realm = new RealmBuilder().Build();
    ContentType originalType = new ContentTypeBuilder().WithRealm(realm).WithUniqueName("Page").WithIsInvariant().Build();
    ContentType attemptedType = new ContentTypeBuilder().WithRealm(realm).WithUniqueName("Article").WithIsInvariant().Build();
    Content content = new ContentBuilder().WithContentType(originalType).WithUniqueName("Home").Build();

    ContentTypeCannotBeChangedException exception = new(content, attemptedType);

    Assert.Equal(realm.Id.ToGuid(), exception.Data["RealmId"]);
    Assert.Equal(content.EntityId, exception.Data["ContentId"]);
    Assert.Equal(originalType.EntityId, exception.Data["ExpectedContentTypeId"]);
    Assert.Equal(attemptedType.EntityId, exception.Data["AttemptedContentTypeId"]);
    Assert.Equal("ContentType", exception.Data["PropertyName"]);
    Assert.Equal("The content type of an existing content cannot be changed.", exception.Message);
  }
}
