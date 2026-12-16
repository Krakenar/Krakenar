using Krakenar.Contracts.Messages;

namespace Krakenar.Core.Messages;

public sealed class MessageCannotBeCancelledException : ConflictException
{
  public MessageCannotBeCancelledException(Message message)
    : base($"Only {MessageStatus.Pending} messages can be cancelled.")
  {
    Data["RealmId"] = message.RealmId?.ToGuid();
    Data["MessageId"] = message.EntityId;
    Data["Status"] = message.Status;
  }
}
