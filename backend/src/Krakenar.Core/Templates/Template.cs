using Krakenar.Contracts;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Templates.Events;

namespace Krakenar.Core.Templates;

public sealed class Template : AggregateRoot, IEntityProvider
{
  public const string EntityType = "Template";

  public new TemplateId Id => new(base.Id);
  public StreamId StreamId => Id.StreamId;
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  private UniqueName? _uniqueName = null;
  public UniqueName UniqueName => _uniqueName ?? throw new InvalidOperationException("The template has not been initialized.");
  public DisplayName? DisplayName { get; private set; }
  public Description? Description { get; private set; }

  public TemplateSubject? Subject { get; private set; }
  private TemplateContent? _content = null;
  public TemplateContent Content => _content ?? throw new InvalidOperationException("The template has not been initialized.");

  public Template() : base()
  {
  }

  public Template(TemplateId id, UniqueName uniqueName, TemplateContent content, DateTime? createdOn = null, ActingParty? party = null)
    : base(id.StreamId)
  {
    Raise(new TemplateCreated(uniqueName, content), createdOn, party);
  }
  private void Handle(TemplateCreated @event)
  {
    _uniqueName = @event.UniqueName;

    _content = @event.Content;
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new TemplateDeleted(), deletedOn, party);
    }
  }

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);

  public void SetUniqueName(UniqueName uniqueName, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (!Equals(UniqueName, uniqueName))
    {
      Raise(new TemplateUniqueNameChanged(uniqueName), changedOn, party);
    }
  }
  private void Handle(TemplateUniqueNameChanged @event)
  {
    _uniqueName = @event.UniqueName;
  }

  public void Update(
    Optional<DisplayName>? displayName,
    Optional<Description>? description,
    Optional<TemplateSubject>? subject,
    TemplateContent? content,
    DateTime? updatedOn = null,
    ActingParty? party = null)
  {
    TemplateUpdated @event = new(
      displayName is null || Equals(DisplayName, displayName.Value) ? null : displayName,
      description is null || Equals(Description, description.Value) ? null : description,
      subject is null || Equals(Subject, subject.Value) ? null : subject,
      content is null || Equals(Content, content) ? null : content);

    if (@event.HasChanges)
    {
      Raise(@event, updatedOn, party);
    }
  }
  private void Handle(TemplateUpdated @event)
  {
    if (@event.DisplayName is not null)
    {
      DisplayName = @event.DisplayName.Value;
    }
    if (@event.Description is not null)
    {
      Description = @event.Description.Value;
    }

    if (@event.TemplateSubject is not null)
    {
      Subject = @event.TemplateSubject.Value;
    }
    if (@event.Content is not null)
    {
      _content = @event.Content;
    }
  }

  public override string ToString() => $"{DisplayName?.Value ?? UniqueName.Value} | {base.ToString()}";
}
