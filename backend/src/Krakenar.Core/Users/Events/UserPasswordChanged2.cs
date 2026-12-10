using Krakenar.EventSourcing;

namespace Krakenar.Core.Users.Events;

public sealed record UserPasswordChanged2(string PasswordHash) : DomainEvent;
