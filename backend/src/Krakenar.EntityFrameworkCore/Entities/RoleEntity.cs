using Krakenar.Core.Actors;
using Krakenar.Core.Roles;
using Krakenar.Core.Roles.Events;
using Krakenar.EntityFrameworkCore.Serializers;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class RoleEntity : AggregateEntity, IRealmScopedEntity
{
  public int RoleId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }
  public Guid Id { get; private set; }

  public string UniqueName { get; private set; } = string.Empty;
  public string UniqueNameNormalized { get; private set; } = string.Empty;
  public string? DisplayName { get; private set; }
  public string? Description { get; private set; }

  public string? CustomAttributes { get; private set; }

  public RoleEntity(RoleId roleId, int? realmId, RoleCreated @event) : base(roleId.StreamId, @event)
  {
    RealmId = realmId;
    Id = roleId.EntityId;

    UniqueName = @event.UniqueName.Value;
    UniqueNameNormalized = @event.UniqueName.Normalized;
  }

  private RoleEntity() : base()
  {
  }

  public void Apply(RoleUniqueNameChanged @event)
  {
    base.Apply(@event);

    UniqueName = @event.UniqueName.Value;
    UniqueNameNormalized = @event.UniqueName.Normalized;
  }

  public void Apply(RoleUpdated @event)
  {
    base.Apply(@event);

    if (@event.DisplayName is not null)
    {
      DisplayName = @event.DisplayName.Value?.Value;
    }
    if (@event.Description is not null)
    {
      Description = @event.Description.Value?.Value;
    }

    if (@event.CustomAttributes is not null)
    {
      CustomAttributes = CustomAttributesSerializer.Serialize(@event.CustomAttributes);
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
