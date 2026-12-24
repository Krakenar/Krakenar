using Krakenar.Contracts.Senders;
using Krakenar.Core.Senders;

namespace Krakenar.Core.Messages;

public sealed class MissingRecipientContactException : ConflictException
{
  public MissingRecipientContactException(SenderKind senderKind)
    : base(GetMessage(senderKind))
  {
    Data["SenderKind"] = senderKind;
  }

  private static string GetMessage(SenderKind senderKind) => senderKind switch
  {
    SenderKind.Email => $"The recipient must have an email address when the sender kind is {SenderKind.Email}.",
    SenderKind.Phone => $"The recipient must have a phone number when the sender kind is {SenderKind.Phone}.",
    _ => throw new SenderKindNotSupportedException(senderKind),
  };
}
