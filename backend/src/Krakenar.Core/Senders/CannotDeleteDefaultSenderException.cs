namespace Krakenar.Core.Senders;

public sealed class CannotDeleteDefaultSenderException : ConflictException
{
  public CannotDeleteDefaultSenderException(Sender sender)
    : base("The default sender cannot be deleted while other senders of the same kind exist.")
  {
    Data["RealmId"] = sender.RealmId?.ToGuid();
    Data["SenderId"] = sender.EntityId;
    Data["SenderKind"] = sender.Kind;
  }
}
