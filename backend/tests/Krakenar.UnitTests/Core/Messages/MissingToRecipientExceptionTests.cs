using Krakenar.Contracts.Messages;

namespace Krakenar.Core.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class MissingToRecipientExceptionTests
{
  [Fact(DisplayName = "ctor: it should set PropertyName and mention To recipients.")]
  public void Given_PropertyName_When_Constructed_Then_DataSet()
  {
    MissingToRecipientException exception = new("Recipients");

    Assert.Equal("Recipients", exception.Data["PropertyName"]);
    Assert.Contains(RecipientType.To.ToString(), exception.Message);
  }
}
