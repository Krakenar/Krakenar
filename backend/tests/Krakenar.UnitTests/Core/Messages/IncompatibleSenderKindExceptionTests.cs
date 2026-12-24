using Krakenar.Contracts.Senders;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Core.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class IncompatibleSenderKindExceptionTests
{
  [Fact(DisplayName = "ctor: it should set SenderKind and ContentType.")]
  public void Given_KindAndContentType_When_Constructed_Then_DataSet()
  {
    IncompatibleSenderKindException exception = new(SenderKind.Phone, MediaTypeNames.Text.Html);

    Assert.Equal(SenderKind.Phone, exception.Data["SenderKind"]);
    Assert.Equal(MediaTypeNames.Text.Html, exception.Data["ContentType"]);
    Assert.Contains("compatible", exception.Message, StringComparison.OrdinalIgnoreCase);
  }
}
