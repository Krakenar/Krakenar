using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Templates;
using Krakenar.Core.Templates.Events;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class TemplateEntity : AggregateEntity, IRealmScopedEntity
{
  public int TemplateId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }
  public Guid Id { get; private set; }

  public string UniqueName { get; private set; } = string.Empty;
  public string UniqueNameNormalized { get; private set; } = string.Empty;
  public string? DisplayName { get; private set; }
  public string? Description { get; private set; }

  public string? Subject { get; private set; }
  public string ContentType { get; private set; } = string.Empty;
  public string ContentText { get; private set; } = string.Empty;

  public TemplateEntity(TemplateId templateId, int? realmId, TemplateCreated @event) : base(templateId.StreamId, @event)
  {
    RealmId = realmId;
    Id = templateId.EntityId;

    UniqueName = @event.UniqueName.Value;
    UniqueNameNormalized = @event.UniqueName.Normalized;

    SetContent(@event.Content);
  }

  private TemplateEntity() : base()
  {
  }

  public void Apply(TemplateUniqueNameChanged @event)
  {
    base.Apply(@event);

    UniqueName = @event.UniqueName.Value;
    UniqueNameNormalized = @event.UniqueName.Normalized;
  }

  public void Apply(TemplateUpdated @event)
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

    if (@event.TemplateSubject is not null)
    {
      Subject = @event.TemplateSubject.Value?.Value;
    }
    if (@event.Content is not null)
    {
      SetContent(@event.Content);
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

  private void SetContent(TemplateContent content)
  {
    ContentType = content.Type;
    ContentText = content.Text;
  }

  public override string ToString() => $"{DisplayName ?? UniqueName} | {base.ToString()}";
}
