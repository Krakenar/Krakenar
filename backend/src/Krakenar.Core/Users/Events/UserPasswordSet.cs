using Krakenar.Core.Passwords;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Users.Events;

public sealed record UserPasswordSet(Password Password) : DomainEvent;
