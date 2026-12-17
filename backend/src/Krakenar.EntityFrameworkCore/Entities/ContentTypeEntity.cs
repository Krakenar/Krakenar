using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.Core.Contents.Events;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class ContentTypeEntity : AggregateEntity, IRealmScopedEntity
{
  public int ContentTypeId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }
  public Guid Id { get; private set; }

  public bool IsInvariant { get; private set; }

  public string UniqueName { get; private set; } = string.Empty;
  public string UniqueNameNormalized { get; private set; } = string.Empty;
  public string? DisplayName { get; private set; }
  public string? Description { get; private set; }

  public ContentTypeEntity(ContentTypeId contentTypeId, int? realmId, ContentTypeCreated @event) : base(contentTypeId.StreamId, @event)
  {
    RealmId = realmId;
    Id = contentTypeId.EntityId;

    IsInvariant = @event.IsInvariant;

    UniqueName = @event.UniqueName.Value;
    UniqueNameNormalized = @event.UniqueName.Normalized;
  }

  private ContentTypeEntity() : base()
  {
  }

  public void Apply(ContentTypeUniqueNameChanged @event)
  {
    base.Apply(@event);

    UniqueName = @event.UniqueName.Value;
    UniqueNameNormalized = @event.UniqueName.Normalized;
  }

  public void Apply(ContentTypeUpdated @event)
  {
    base.Apply(@event);

    if (@event.IsInvariant.HasValue)
    {
      IsInvariant = @event.IsInvariant.Value;
    }
    if (@event.DisplayName is not null)
    {
      DisplayName = @event.DisplayName.Value?.Value;
    }
    if (@event.Description is not null)
    {
      Description = @event.Description.Value?.Value;
    }
  }

  public override IReadOnlyCollection<ActorId> GetActorIds()
  {
    HashSet<ActorId> actorIds = new(base.GetActorIds());
    if (Realm is not null)
    {
      actorIds.AddRange(Realm.GetActorIds());
    }
    return actorIds;
  }

  public override string ToString() => $"{DisplayName ?? UniqueName} | {base.ToString()}";
}
