using Krakenar.Contracts;
using Krakenar.Core.Actors;
using Krakenar.Core.ApiKeys.Events;
using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Logitar;

namespace Krakenar.Core.ApiKeys;

public sealed class ApiKey : AggregateRoot, IEntityProvider
{
  public const string EntityType = "ApiKey";

  public new ApiKeyId Id => new(base.Id);
  public StreamId StreamId => Id.StreamId;
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  private string? _secretHash;
  public string SecretHash => _secretHash ?? throw new InvalidOperationException("The API key has not been initialized.");

  private DisplayName? _displayName;
  public DisplayName DisplayName => _displayName ?? throw new InvalidOperationException("The API key has not been initialized.");
  public Description? Description { get; private set; }

  public DateTime? ExpiresOn { get; private set; }

  private readonly Dictionary<Identifier, CustomAttributeValue> _customAttributes = [];
  public IReadOnlyDictionary<Identifier, CustomAttributeValue> CustomAttributes => _customAttributes.AsReadOnly();

  private readonly HashSet<RoleId> _roleIds = [];
  public IReadOnlySet<RoleId> RoleIds => _roleIds.AsReadOnly();

  public ApiKey() : base()
  {
  }

  public ApiKey(ApiKeyId id, Password secretHash, DisplayName displayName, DateTime? createdOn = null, ActingParty? party = null)
    : base(id.StreamId)
  {
    Raise(new ApiKeyCreated(secretHash.Encode(), displayName), createdOn, party);
  }
  private void Handle(ApiKeyCreated @event)
  {
    _secretHash = @event.SecretHash;

    _displayName = @event.DisplayName;
  }

  public void Assign(Role role, DateTime? assignedOn = null, ActingParty? party = null)
  {
    RealmMismatchException.ThrowIfMismatch(this, role);

    if (!HasRole(role))
    {
      Raise(new ApiKeyRoleAssigned(role.Id), assignedOn, party);
    }
  }
  private void Handle(ApiKeyRoleAssigned @event)
  {
    _roleIds.Add(@event.RoleId);
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new ApiKeyDeleted(), deletedOn, party);
    }
  }

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);

  public bool HasRole(Role role) => HasRole(role.Id);
  public bool HasRole(RoleId roleId) => _roleIds.Contains(roleId);

  public bool IsExpired(DateTime? moment = null) => ExpiresOn.HasValue && ExpiresOn.Value.AsUniversalTime() <= (moment?.AsUniversalTime() ?? DateTime.UtcNow);

  public void Unassign(Role role, DateTime? unassignedOn = null, ActingParty? party = null)
  {
    RealmMismatchException.ThrowIfMismatch(this, role);

    if (HasRole(role))
    {
      Raise(new ApiKeyRoleUnassigned(role.Id), unassignedOn, party);
    }
  }
  private void Handle(ApiKeyRoleUnassigned @event)
  {
    _roleIds.Remove(@event.RoleId);
  }

  public void Update(
    DisplayName? displayName,
    Optional<Description>? description,
    Optional<DateTime?>? expiresOn,
    IReadOnlyDictionary<Identifier, CustomAttributeValue>? customAttributes,
    DateTime? updatedOn = null,
    ActingParty? party = null)
  {
    if (expiresOn is not null)
    {
      expiresOn = new Optional<DateTime?>(expiresOn.Value?.AsUniversalTime());
    }

    ApiKeyUpdated @event = new(
      displayName is null || Equals(DisplayName, displayName) ? null : displayName,
      description is null || Equals(Description, description.Value) ? null : description,
      expiresOn is null || Equals(ExpiresOn, expiresOn.Value) ? null : expiresOn,
      customAttributes is null || CustomAttributesHelper.AreEqual(CustomAttributes, customAttributes) ? null : customAttributes);

    if (@event.HasChanges)
    {
      Raise(@event, updatedOn, party);
    }
  }
  private void Handle(ApiKeyUpdated @event)
  {
    if (@event.DisplayName is not null)
    {
      _displayName = @event.DisplayName;
    }
    if (@event.Description is not null)
    {
      Description = @event.Description.Value;
    }

    if (@event.ExpiresOn is not null)
    {
      ExpiresOn = @event.ExpiresOn.Value?.AsUniversalTime();
    }

    if (@event.CustomAttributes is not null)
    {
      _customAttributes.Clear();
      foreach (KeyValuePair<Identifier, CustomAttributeValue> customAttribute in @event.CustomAttributes)
      {
        _customAttributes[customAttribute.Key] = customAttribute.Value;
      }
    }
  }

  public override string ToString() => $"{DisplayName} | {base.ToString()}";
}
