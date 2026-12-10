using Krakenar.EventSourcing;

namespace Krakenar.Core.Sessions.Events;

public sealed record SessionRenewed(string SecretHash, IReadOnlyDictionary<Identifier, CustomAttributeValue>? CustomAttributes) : DomainEvent;
