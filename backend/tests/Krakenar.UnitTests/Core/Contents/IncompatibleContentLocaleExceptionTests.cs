using Krakenar.Builders;
using Krakenar.Core.Realms;

namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class IncompatibleContentLocaleExceptionTests
{
  [Fact(DisplayName = "ctor: it should store data for a variant content type.")]
  public void Given_VariantContentType_When_Constructed_Then_DataSet()
  {
    Realm realm = new RealmBuilder().Build();
    ContentType contentType = new ContentTypeBuilder().WithRealm(realm).WithUniqueName("Page").Build();

    IncompatibleContentLocaleException exception = new(contentType, language: null, "Language");

    Assert.Equal(realm.Id.ToGuid(), exception.Data["RealmId"]);
    Assert.Equal(contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Null(exception.Data["Language"]);
    Assert.Equal("Language", exception.Data["PropertyName"]);
    Assert.Equal("A locale must be specified for a variant content type.", exception.Message);
  }

  [Fact(DisplayName = "ctor: it should store data for an invariant content type.")]
  public void Given_InvariantContentType_When_Constructed_Then_DataSet()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Settings").WithIsInvariant().Build();

    IncompatibleContentLocaleException exception = new(contentType, "en", "Language");

    Assert.Null(exception.Data["RealmId"]);
    Assert.Equal(contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal("en", exception.Data["Language"]);
    Assert.Equal("A locale cannot be specified for an invariant content type.", exception.Message);
  }

  [Fact(DisplayName = "ThrowIfNotCompatible: it should allow an invariant content type without a language.")]
  public void Given_InvariantWithoutLanguage_When_ThrowIfNotCompatible_Then_NoException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Settings").WithIsInvariant().Build();

    IncompatibleContentLocaleException.ThrowIfNotCompatible(contentType, language: null, "Language");
    IncompatibleContentLocaleException.ThrowIfNotCompatible(contentType, "   ", "Language");
  }

  [Fact(DisplayName = "ThrowIfNotCompatible: it should allow a variant content type with a language.")]
  public void Given_VariantWithLanguage_When_ThrowIfNotCompatible_Then_NoException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();

    IncompatibleContentLocaleException.ThrowIfNotCompatible(contentType, "en", "Language");
  }

  [Theory(DisplayName = "ThrowIfNotCompatible: it should throw when a variant content type has no language.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_VariantWithoutLanguage_When_ThrowIfNotCompatible_Then_Thrown(string? language)
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();

    var exception = Assert.Throws<IncompatibleContentLocaleException>(
      () => IncompatibleContentLocaleException.ThrowIfNotCompatible(contentType, language, "Language"));

    Assert.Equal(language, exception.Data["Language"]);
  }

  [Fact(DisplayName = "ThrowIfNotCompatible: it should throw when an invariant content type has a language.")]
  public void Given_InvariantWithLanguage_When_ThrowIfNotCompatible_Then_Thrown()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Settings").WithIsInvariant().Build();

    Assert.Throws<IncompatibleContentLocaleException>(
      () => IncompatibleContentLocaleException.ThrowIfNotCompatible(contentType, "en", "Language"));
  }
}
