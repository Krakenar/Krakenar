using Krakenar.Core.Contacts;

namespace Krakenar.Core.Senders.Events;

public sealed record SenderEmailChanged(Email Email) : DomainEvent;
