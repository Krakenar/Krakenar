using Krakenar.EventSourcing;

namespace Krakenar.Core.Users.Events;

public sealed record UserUniqueNameChanged2(UniqueName UniqueName) : DomainEvent;
