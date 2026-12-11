namespace Krakenar.Core.Senders.Events;

public sealed record SenderDefaultChanged(bool IsDefault) : DomainEvent;
