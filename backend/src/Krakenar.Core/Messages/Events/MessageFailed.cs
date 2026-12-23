namespace Krakenar.Core.Messages.Events;

public sealed record MessageFailed(IReadOnlyDictionary<string, string>? Data) : DomainEvent;
