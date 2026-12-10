using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;

namespace Krakenar.Core.Configuration.Events;

public sealed record ConfigurationInitialized(SigningKey SigningKey, UniqueNameSettings UniqueNameSettings, PasswordSettings PasswordSettings) : DomainEvent;
