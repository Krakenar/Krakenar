using Krakenar.EventSourcing;

namespace Krakenar.Core.Realms.Events;

public sealed record RealmDeleted : DomainEvent, IDeleteEvent;
