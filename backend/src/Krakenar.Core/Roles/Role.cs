using Krakenar.Contracts;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles.Events;

namespace Krakenar.Core.Roles;

public sealed class Role : AggregateRoot, IEntityProvider
{
  public const string EntityType = "Role";

  public new RoleId Id => new(base.Id);
  public StreamId StreamId => Id.StreamId;
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  private UniqueName? _uniqueName = null;
  public UniqueName UniqueName => _uniqueName ?? throw new InvalidOperationException("The role has not been initialized.");
  public DisplayName? DisplayName { get; private set; }
  public Description? Description { get; private set; }

  private readonly Dictionary<Identifier, CustomAttributeValue> _customAttributes = [];
  public IReadOnlyDictionary<Identifier, CustomAttributeValue> CustomAttributes => _customAttributes.AsReadOnly();

  public Role() : base()
  {
  }

  public Role(RoleId id, UniqueName uniqueName, DateTime? createdOn = null, ActingParty? party = null)
    : base(id.StreamId)
  {
    Raise(new RoleCreated(uniqueName), createdOn, party);
  }
  private void Handle(RoleCreated @event)
  {
    _uniqueName = @event.UniqueName;
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new RoleDeleted(), deletedOn, party);
    }
  }

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);

  public void SetUniqueName(UniqueName uniqueName, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (!Equals(UniqueName, uniqueName))
    {
      Raise(new RoleUniqueNameChanged(uniqueName), changedOn, party);
    }
  }
  private void Handle(RoleUniqueNameChanged @event)
  {
    _uniqueName = @event.UniqueName;
  }

  public void Update(
    Optional<DisplayName>? displayName,
    Optional<Description>? description,
    IReadOnlyDictionary<Identifier, CustomAttributeValue>? customAttributes,
    DateTime? updatedOn = null,
    ActingParty? party = null)
  {
    RoleUpdated @event = new(
      displayName is null || Equals(DisplayName, displayName.Value) ? null : displayName,
      description is null || Equals(Description, description.Value) ? null : description,
      customAttributes is null || CustomAttributesHelper.AreEqual(CustomAttributes, customAttributes) ? null : customAttributes);

    if (@event.HasChanges)
    {
      Raise(@event, updatedOn, party);
    }
  }
  private void Handle(RoleUpdated @event)
  {
    if (@event.DisplayName is not null)
    {
      DisplayName = @event.DisplayName.Value;
    }
    if (@event.Description is not null)
    {
      Description = @event.Description.Value;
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

  public override string ToString() => $"{DisplayName?.Value ?? UniqueName.Value} | {base.ToString()}";
}
