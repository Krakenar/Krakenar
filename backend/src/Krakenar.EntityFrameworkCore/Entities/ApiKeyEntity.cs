using Krakenar.Core.Actors;
using Krakenar.Core.ApiKeys;
using Krakenar.Core.ApiKeys.Events;
using Krakenar.EntityFrameworkCore.Serializers;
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

  public List<ApiKeyRoleEntity> Roles { get; private set; } = [];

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

    if (!Roles.Any(r => r.RoleId == role.RoleId))
    {
      Roles.Add(new ApiKeyRoleEntity(this, role));
    }
  }

  public void Apply(ApiKeyRoleUnassigned @event)
  {
    base.Apply(@event);

    ApiKeyRoleEntity? entity = Roles.SingleOrDefault(r => r.Role?.StreamId == @event.RoleId.Value);
    if (entity is not null)
    {
      Roles.Remove(entity);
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
    foreach (ApiKeyRoleEntity entity in Roles)
    {
      if (entity.Role is not null)
      {
        actorIds.AddRange(entity.Role.GetActorIds());
      }
    }
    return actorIds;
  }

  public override string ToString() => $"{DisplayName} | {base.ToString()}";
}
