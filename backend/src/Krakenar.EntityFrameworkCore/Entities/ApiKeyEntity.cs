using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.ApiKeys;
using Krakenar.Core.ApiKeys.Events;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class ApiKeyEntity : AggregateEntity, IRealmScopedEntity
{
  public int ApiKeyId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }
  public Guid Id { get; private set; }

  public string SecretHash { get; private set; } = string.Empty;

  public string DisplayName { get; private set; } = string.Empty;
  public string? Description { get; private set; }
  public DateTime? ExpiresOn { get; private set; }

  public DateTime? AuthenticatedOn { get; private set; }

  public string? CustomAttributes { get; private set; }

  public List<RoleEntity> Roles { get; private set; } = [];

  public ApiKeyEntity(ApiKeyId apiKeyId, int? realmId, ApiKeyCreated @event) : base(apiKeyId.StreamId, @event)
  {
    RealmId = realmId;
    Id = apiKeyId.EntityId;

    SecretHash = @event.SecretHash;

    DisplayName = @event.DisplayName.Value;
  }

  private ApiKeyEntity() : base()
  {
  }

  public void Apply(RoleEntity role, ApiKeyRoleAssigned @event)
  {
    Apply(@event);

    if (!Roles.Any(x => x.StreamId == role.StreamId))
    {
      Roles.Add(role);
    }
  }

  public void Apply(ApiKeyRoleUnassigned @event)
  {
    base.Apply(@event);

    RoleEntity? role = Roles.SingleOrDefault(x => x.StreamId == @event.RoleId.Value);
    if (role is not null)
    {
      Roles.Remove(role);
    }
  }

  public void Apply(ApiKeyUpdated @event)
  {
    base.Apply(@event);

    if (@event.DisplayName is not null)
    {
      DisplayName = @event.DisplayName.Value;
    }
    if (@event.Description is not null)
    {
      Description = @event.Description.Value?.Value;
    }
    if (@event.ExpiresOn is not null)
    {
      ExpiresOn = @event.ExpiresOn.Value?.AsUniversalTime();
    }

    if (@event.CustomAttributes is not null)
    {
      CustomAttributes = CustomAttributesHelper.Serialize(@event.CustomAttributes);
    }
  }

  public override IReadOnlyCollection<ActorId> GetActorIds()
  {
    HashSet<ActorId> actorIds = new(base.GetActorIds());
    if (Realm is not null)
    {
      actorIds.AddRange(Realm.GetActorIds());
    }
    foreach (RoleEntity role in Roles)
    {
      actorIds.AddRange(role.GetActorIds());
    }
    return actorIds;
  }

  public override string ToString() => $"{DisplayName} | {base.ToString()}";
}
