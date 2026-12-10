using Krakenar.EventSourcing;

namespace Krakenar.Core.Users.Events;

public sealed record UserPasswordSet(string PasswordHash) : DomainEvent;
