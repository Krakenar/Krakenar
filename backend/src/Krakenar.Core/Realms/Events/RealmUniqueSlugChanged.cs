using Krakenar.EventSourcing;

namespace Krakenar.Core.Realms.Events;

public sealed record RealmUniqueSlugChanged(Slug UniqueSlug) : DomainEvent;
