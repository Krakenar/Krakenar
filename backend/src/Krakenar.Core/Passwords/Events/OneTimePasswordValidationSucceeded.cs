namespace Krakenar.Core.Passwords.Events;

public sealed record OneTimePasswordValidationSucceeded(IReadOnlyDictionary<Identifier, CustomAttributeValue>? CustomAttributes = null) : DomainEvent;
