using Krakenar.Contracts;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles.Events;

namespace Krakenar.Core.Roles;

public class Role : AggregateRoot, IEntityProvider
{
  public const string EntityType = "Role";

  public int RoleId { get; private set; }
  public override string EntityId { get; protected set; } = string.Empty;

  public Realm? Realm { get; private set; }
  public int? RealmId { get; private set; }

  public Guid Id { get; private set; }
  public override long Version { get; protected set; }

  public string UniqueName { get; private set; } = string.Empty;
  public string UniqueNameNormalized { get; private set; } = string.Empty;
  public string? DisplayName { get; private set; }
  public string? Description { get; private set; }

  public string? CustomAttributes { get; private set; }

  public override string? CreatedBy { get; protected set; }
  public override DateTime CreatedOn { get; protected set; }

  public override string? UpdatedBy { get; protected set; }
  public override DateTime UpdatedOn { get; protected set; }

  public Role(UniqueName uniqueName, Realm? realm = null, Guid? id = null, DateTime? createdOn = null, ActingParty? party = null)
  {
    Realm = realm;
    RealmId = realm?.RealmId;

    Id = id ?? Guid.NewGuid();

    UniqueName = uniqueName.Value;
    UniqueNameNormalized = uniqueName.Normalized;

    EntityId = GetEntityId().ToString();
    Record(new RoleCreated(Realm?.Id, UniqueName), createdOn, party);
  }

  private Role()
  {
  }

  public virtual EntityId GetEntityId()
  {
    if (RealmId.HasValue && Realm is null)
    {
      throw new InvalidOperationException("The realm is required.");
    }
    return new EntityId(EntityType, Id, Realm?.Id);
  }

  public virtual void SetUniqueName(UniqueName uniqueName, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (UniqueName != uniqueName.Value)
    {
      RoleUniqueNameChanged @event = new(new Change<string>(UniqueName, uniqueName.Value));
      UniqueName = uniqueName.Value;
      UniqueNameNormalized = uniqueName.Normalized;

      Record(@event, changedOn, party);
    }
  }

  public virtual void Update(
    Optional<DisplayName>? displayName,
    Optional<Description>? description,
    IEnumerable<CustomAttribute>? customAttributes,
    DateTime? updatedOn = null,
    ActingParty? party = null)
  {
    RoleUpdated @event = new();

    if (displayName is not null)
    {
      if (DisplayName != displayName.Value?.Value)
      {
        @event.DisplayName = new Change<string>(DisplayName, displayName.Value?.Value);
        DisplayName = displayName.Value?.Value;
      }
    }

    if (description is not null)
    {
      if (Description != description.Value?.Value)
      {
        @event.Description = new Change<string>(Description, description.Value?.Value);
        Description = description.Value?.Value;
      }
    }

    if (customAttributes is not null)
    {
      IReadOnlyDictionary<string, string> old = CustomAttributesHelper.Decode(CustomAttributes);
      IReadOnlyDictionary<string, string> @new = CustomAttributesHelper.ToDictionary(customAttributes);
      if (!CustomAttributesHelper.AreEqual(old, @new))
      {
        @event.CustomAttributes = new Change<IReadOnlyDictionary<string, string>>(old, @new);
        CustomAttributes = CustomAttributesHelper.Encode(@new);
      }
    }

    if (@event.HasChanges)
    {
      Record(@event, updatedOn, party);
    }
  }

  public override string ToString() => $"{DisplayName ?? UniqueName} | {base.ToString()}";
}
