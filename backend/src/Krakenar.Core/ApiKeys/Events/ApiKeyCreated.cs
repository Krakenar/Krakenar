namespace Krakenar.Core.ApiKeys.Events;

public sealed record ApiKeyCreated(string SecretHash, DisplayName DisplayName) : DomainEvent;
