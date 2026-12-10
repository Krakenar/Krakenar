namespace Krakenar.Core.Users.Events;

public sealed record UserCreated(UniqueName UniqueName, string? PasswordHash) : DomainEvent;
