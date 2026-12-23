namespace Krakenar.Core.Messages.Events;

public sealed record MessageSucceeded(IReadOnlyDictionary<string, string>? Data) : DomainEvent;
