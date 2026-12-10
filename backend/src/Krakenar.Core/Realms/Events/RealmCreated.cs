using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Realms.Events;

public sealed record RealmCreated(
  Slug UniqueSlug,
  SigningKey SigningKey,
  UniqueNameSettings UniqueNameSetings,
  PasswordSettings PasswordSettings,
  bool RequireUniqueEmail,
  bool RequireConfirmedAccount) : DomainEvent;
