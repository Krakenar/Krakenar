using Krakenar.Core.Tokens;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Realms.Events;

public sealed record RealmSigningKeyRotated(SigningKey SigningKey) : DomainEvent;
