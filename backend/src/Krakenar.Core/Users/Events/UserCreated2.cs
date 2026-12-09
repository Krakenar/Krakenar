using Krakenar.Core.Passwords;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Users.Events;

public sealed record UserCreated2(UniqueName UniqueName, Password? Password) : DomainEvent;
