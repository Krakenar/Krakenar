using Krakenar.Core.Users;

namespace Krakenar.Core.Sessions.Events;

public sealed record SessionCreated(UserId UserId, string? SecretHash, IReadOnlyDictionary<Identifier, CustomAttributeValue>? CustomAttributes) : DomainEvent;
