using Krakenar.Core.Tokens;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Configuration.Events;

public sealed record ConfigurationSigningKeyRotated(SigningKey SigningKey) : DomainEvent;
