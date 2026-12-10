using Krakenar.EventSourcing;

namespace Krakenar.Core.Users.Events;

public sealed record UserPasswordReset(string PasswordHash) : DomainEvent;
