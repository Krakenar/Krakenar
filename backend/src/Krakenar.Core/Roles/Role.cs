using Krakenar.Contracts;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles.Events;
using Logitar;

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

  public Role(string uniqueName, Realm? realm = null, Guid? id = null, DateTime? createdOn = null, ActingParty? party = null)
  {
    Realm = realm;
    RealmId = realm?.RealmId;

    Id = id ?? Guid.NewGuid();

    UniqueName = uniqueName.Trim();
    UniqueNameNormalized = UniqueName.ToUpperInvariant();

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

  public virtual void SetUniqueName(string uniqueName, DateTime? changedOn = null, ActingParty? party = null)
  {
    uniqueName = uniqueName.Trim();
    if (UniqueName != uniqueName)
    {
      RoleUniqueNameChanged @event = new(new Change<string>(UniqueName, uniqueName));
      UniqueName = uniqueName;
      UniqueNameNormalized = UniqueName.ToUpperInvariant();

      Record(@event, changedOn, party);
    }
  }

  public virtual void Update(
    Optional<string>? displayName,
    Optional<string>? description,
    IEnumerable<CustomAttributeDto>? customAttributes,
    DateTime? updatedOn = null,
    ActingParty? party = null)
  {
    RoleUpdated @event = new();

    if (displayName is not null)
    {
      string? displayNameValue = displayName.Value?.CleanTrim();
      if (DisplayName != displayNameValue)
      {
        @event.DisplayName = new Change<string>(DisplayName, displayNameValue);
        DisplayName = displayNameValue;
      }
    }

    if (description is not null)
    {
      string? descriptionValue = description.Value?.CleanTrim();
      if (Description != descriptionValue)
      {
        @event.Description = new Change<string>(Description, descriptionValue);
        Description = descriptionValue;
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

    if (@event.HasChanges())
    {
      Record(@event, updatedOn, party);
    }
  }

  public override string ToString() => $"{DisplayName ?? UniqueName} | {base.ToString()}";
}
