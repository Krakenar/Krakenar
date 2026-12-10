using Krakenar.Core.Tokens;

namespace Krakenar.Core.Realms.Events;

public sealed record RealmSigningKeyRotated(SigningKey SigningKey) : DomainEvent;
