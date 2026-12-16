using Krakenar.Contracts.Senders;

namespace Krakenar.Core.Messages;

public sealed class IncompatibleSenderKindException : DomainException
{
  public IncompatibleSenderKindException(SenderKind senderKind, string contentType)
    : base("The specified sender kind is not compatible with the message content type.")
  {
    Data["SenderKind"] = senderKind;
    Data["ContentType"] = contentType;
  }
}
