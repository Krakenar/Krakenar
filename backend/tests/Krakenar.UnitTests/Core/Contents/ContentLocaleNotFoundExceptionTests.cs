using Krakenar.Builders;
using Krakenar.Core.Localization;
using Krakenar.Core.Realms;

namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class ContentLocaleNotFoundExceptionTests
{
  [Fact(DisplayName = "ctor: it should store content and language identifiers.")]
  public void Given_ContentAndLanguage_When_Constructed_Then_DataSet()
  {
    Realm realm = new RealmBuilder().Build();
    ContentType contentType = new ContentTypeBuilder().WithRealm(realm).WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithUniqueName("Home").Build();
    LanguageId languageId = LanguageId.NewId(realm.Id);

    ContentLocaleNotFoundException exception = new(content, languageId);

    Assert.Equal(realm.Id.ToGuid(), exception.Data["RealmId"]);
    Assert.Equal(content.EntityId, exception.Data["ContentId"]);
    Assert.Equal(languageId.EntityId, exception.Data["LanguageId"]);
    Assert.Equal(languageId.EntityId.ToString(), exception.Data["AttemptedValue"]);
    Assert.Equal("Language", exception.Data["PropertyName"]);
  }
}
