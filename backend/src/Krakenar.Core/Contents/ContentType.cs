using Krakenar.Contracts;
using Krakenar.Core.Actors;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Realms;

namespace Krakenar.Core.Contents;

public sealed class ContentType : AggregateRoot, IEntityProvider
{
  public const string EntityType = "ContentType";

  public new ContentTypeId Id => new(base.Id);
  public StreamId StreamId => Id.StreamId;
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  public bool IsInvariant { get; private set; }

  private UniqueName? _uniqueName = null;
  public UniqueName UniqueName => _uniqueName ?? throw new InvalidOperationException("The content type has not been initialized.");
  public DisplayName? DisplayName { get; private set; }
  public Description? Description { get; private set; }

  public ContentType() : base()
  {
  }

  public ContentType(ContentTypeId id, UniqueName uniqueName, bool isInvariant = false, DateTime? createdOn = null, ActingParty? party = null)
    : base(id.StreamId)
  {
    Raise(new ContentTypeCreated(isInvariant, uniqueName), createdOn, party);
  }
  private void Handle(ContentTypeCreated @event)
  {
    IsInvariant = @event.IsInvariant;

    _uniqueName = @event.UniqueName;
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new ContentTypeDeleted(), deletedOn, party);
    }
  }

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);

  public void SetUniqueName(UniqueName uniqueName, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (!Equals(UniqueName, uniqueName))
    {
      Raise(new ContentTypeUniqueNameChanged(uniqueName), changedOn, party);
    }
  }
  private void Handle(ContentTypeUniqueNameChanged @event)
  {
    _uniqueName = @event.UniqueName;
  }

  public void Update(
    bool? isInvariant,
    Optional<DisplayName>? displayName,
    Optional<Description>? description,
    DateTime? updatedOn = null,
    ActingParty? party = null)
  {
    ContentTypeUpdated @event = new(
      isInvariant is null || IsInvariant == isInvariant.Value ? null : isInvariant,
      displayName is null || Equals(DisplayName, displayName.Value) ? null : displayName,
      description is null || Equals(Description, description.Value) ? null : description);

    if (@event.HasChanges)
    {
      Raise(@event, updatedOn, party);
    }
  }
  private void Handle(ContentTypeUpdated @event)
  {
    if (@event.IsInvariant.HasValue)
    {
      IsInvariant = @event.IsInvariant.Value;
    }
    if (@event.DisplayName is not null)
    {
      DisplayName = @event.DisplayName.Value;
    }
    if (@event.Description is not null)
    {
      Description = @event.Description.Value;
    }
  }

  public override string ToString() => $"{DisplayName?.Value ?? UniqueName.Value} | {base.ToString()}";
}
