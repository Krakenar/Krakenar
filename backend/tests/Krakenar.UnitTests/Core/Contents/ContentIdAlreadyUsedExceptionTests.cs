namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class ContentIdAlreadyUsedExceptionTests
{
  [Fact(DisplayName = "ctor: it should store content identity and property name.")]
  public void Given_ContentId_When_Constructed_Then_DataSet()
  {
    ContentId contentId = ContentId.NewId(null);

    ContentIdAlreadyUsedException exception = new(contentId, "Id");

    Assert.Null(exception.Data["RealmId"]);
    Assert.Equal(contentId.EntityId, exception.Data["ContentId"]);
    Assert.Equal("Id", exception.Data["PropertyName"]);
  }
}
