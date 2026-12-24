using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Sessions;
using Krakenar.Core.Sessions.Events;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.EntityFrameworkCore.Serializers;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class SessionEntity : AggregateEntity, IRealmScopedEntity
{
  public int SessionId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }
  public Guid Id { get; private set; }

  public UserEntity? User { get; private set; }
  public int UserId { get; private set; }

  public bool IsPersistent { get; private set; }
  public string? SecretHash { get; private set; }

  public bool IsActive { get; private set; }
  public string? SignedOutBy { get; private set; }
  public DateTime? SignedOutOn { get; private set; }

  public string? CustomAttributes { get; private set; }

  public SessionEntity(SessionId sessionId, int? realmId, int userId, SessionCreated @event) : base(sessionId.StreamId, @event)
  {
    RealmId = realmId;
    Id = sessionId.EntityId;

    UserId = userId;

    SetSecretHash(@event.SecretHash);

    IsActive = true;

    if (@event.CustomAttributes is not null)
    {
      CustomAttributes = CustomAttributesSerializer.Serialize(@event.CustomAttributes);
    }
  }

  private SessionEntity() : base()
  {
  }

  public void Apply(SessionRenewed @event)
  {
    base.Apply(@event);

    SetSecretHash(@event.SecretHash);

    if (@event.CustomAttributes is not null)
    {
      MergeCustomAttributes(@event.CustomAttributes);
    }
  }

  public void Apply(SessionSignedOut @event)
  {
    base.Apply(@event);

    IsActive = false;
    SignedOutBy = @event.GetActorId();
    SignedOutOn = @event.OccurredOn.AsUniversalTime();
  }

  public override IReadOnlyCollection<ActorId> GetActorIds()
  {
    HashSet<ActorId> actorIds = new(base.GetActorIds());
    if (User is not null)
    {
      actorIds.AddRange(User.GetActorIds());
    }
    if (SignedOutBy is not null)
    {
      actorIds.Add(new ActorId(SignedOutBy));
    }
    return actorIds;
  }

  private void MergeCustomAttributes(IReadOnlyDictionary<Identifier, CustomAttributeValue> changes)
  {
    Dictionary<string, string> customAttributes = CustomAttributesSerializer.Deserialize(CustomAttributes);
    foreach (KeyValuePair<Identifier, CustomAttributeValue> customAttribute in changes)
    {
      customAttributes[customAttribute.Key.Value] = customAttribute.Value.Value;
    }
    CustomAttributes = CustomAttributesSerializer.Serialize(customAttributes);
  }

  private void SetSecretHash(string? secretHash)
  {
    IsPersistent = secretHash is not null;
    SecretHash = secretHash;
  }
}
