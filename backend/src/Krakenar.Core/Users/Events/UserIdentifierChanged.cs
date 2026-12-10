namespace Krakenar.Core.Users.Events;

public sealed record UserIdentifierChanged(Identifier Key, CustomIdentifierValue Value) : DomainEvent;
