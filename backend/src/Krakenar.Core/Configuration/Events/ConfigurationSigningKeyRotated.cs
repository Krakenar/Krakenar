using Krakenar.Core.Tokens;

namespace Krakenar.Core.Configuration.Events;

public sealed record ConfigurationSigningKeyRotated(SigningKey SigningKey) : DomainEvent;
