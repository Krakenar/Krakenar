namespace Krakenar.Core.Users.Events;

public sealed record UserUniqueNameChanged(UniqueName UniqueName) : DomainEvent;
