using Krakenar.Contracts.Senders;
using Krakenar.Core.Contacts;
using Krakenar.Core.Senders;

namespace Krakenar.Core.Messages;

public sealed class MessageSender
{
  public SenderId Id { get; }
  public bool IsDefault { get; }
  public Email? Email { get; }
  public Phone? Phone { get; }
  public DisplayName? DisplayName { get; }
  public SenderProvider Provider { get; }

  public MessageSender(SenderId id, bool isDefault, Email? email, Phone? phone, DisplayName? displayName, SenderProvider provider)
  {
    Id = id;
    IsDefault = isDefault;
    Email = email;
    Phone = phone;
    DisplayName = displayName;
    Provider = provider;
  }

  public static MessageSender Create(Sender sender) => new(
    sender.Id,
    sender.IsDefault,
    sender.Kind == SenderKind.Email ? sender.Email : null,
    sender.Kind == SenderKind.Phone ? sender.Phone : null,
    sender.DisplayName,
    sender.Provider);

  public override bool Equals(object? obj) => obj is MessageSender sender && sender.Id.Equals(Id);
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString()
  {
    StringBuilder value = new();
    if (DisplayName is not null)
    {
      value.Append(DisplayName).Append(" <");
    }
    if (Email is not null)
    {
      value.Append(Email);
    }
    else if (Phone is not null)
    {
      value.Append(Phone);
    }
    if (DisplayName is not null)
    {
      value.Append('>');
    }
    value.Append(" | ").Append(base.ToString()).Append(" (Id=").Append(Id).Append(')');
    return value.ToString();
  }
}
