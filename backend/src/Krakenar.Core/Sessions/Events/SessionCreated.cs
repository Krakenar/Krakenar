using Krakenar.Core.Users;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Sessions.Events;

public sealed record SessionCreated(UserId UserId, string? SecretHash, IReadOnlyDictionary<Identifier, CustomAttributeValue>? CustomAttributes) : DomainEvent;
