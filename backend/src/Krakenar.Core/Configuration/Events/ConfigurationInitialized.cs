using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Configuration.Events;

public sealed record ConfigurationInitialized(SigningKey SigningKey, UniqueNameSettings UniqueNameSettings, PasswordSettings PasswordSettings) : DomainEvent;
