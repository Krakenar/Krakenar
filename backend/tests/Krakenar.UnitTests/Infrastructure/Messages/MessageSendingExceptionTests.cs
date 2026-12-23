namespace Krakenar.Infrastructure.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class MessageSendingExceptionTests
{
  [Fact(DisplayName = "Constructor: it should keep provider data when supplied.")]
  public void Given_ProviderData_When_Constructed_Then_DataStored()
  {
    Dictionary<string, string> data = new() { ["code"] = "550" };

    MessageSendingException exception = new(data);

    Assert.Equal("An error occurred while sending the message.", exception.Message);
    Assert.Same(data, exception.ProviderData);
  }

  [Fact(DisplayName = "Constructor: it should allow missing provider data.")]
  public void Given_NoProviderData_When_Constructed_Then_DataIsNull()
  {
    MessageSendingException exception = new();

    Assert.Null(exception.ProviderData);
  }
}
