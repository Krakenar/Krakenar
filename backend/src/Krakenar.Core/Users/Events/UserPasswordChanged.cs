using Krakenar.EventSourcing;

namespace Krakenar.Core.Users.Events;

public sealed record UserPasswordChanged(string PasswordHash) : DomainEvent;
