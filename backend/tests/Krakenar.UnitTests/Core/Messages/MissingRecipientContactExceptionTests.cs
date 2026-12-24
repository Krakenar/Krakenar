using Krakenar.Contracts.Senders;
using Krakenar.Core.Senders;

namespace Krakenar.Core.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class MissingRecipientContactExceptionTests
{
  [Theory(DisplayName = "ctor: it should set SenderKind and a kind-specific message.")]
  [InlineData(SenderKind.Email)]
  [InlineData(SenderKind.Phone)]
  public void Given_SupportedSenderKind_When_Constructed_Then_DataSet(SenderKind senderKind)
  {
    MissingRecipientContactException exception = new(senderKind);

    Assert.Equal(senderKind, exception.Data["SenderKind"]);
    Assert.Contains(senderKind.ToString(), exception.Message);
  }

  [Fact(DisplayName = "ctor: it should throw SenderKindNotSupportedException for an unsupported kind.")]
  public void Given_UnsupportedSenderKind_When_Constructed_Then_SenderKindNotSupportedException()
  {
    Assert.Throws<SenderKindNotSupportedException>(() => new MissingRecipientContactException((SenderKind)999));
  }
}
