using Krakenar.Core.Contacts;

namespace Krakenar.Core.Senders.Events;

public sealed record SenderPhoneChanged(Phone Phone) : DomainEvent;
