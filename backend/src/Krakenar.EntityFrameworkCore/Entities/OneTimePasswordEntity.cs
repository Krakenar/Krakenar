using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Passwords;
using Krakenar.Core.Passwords.Events;
using Krakenar.EntityFrameworkCore.Serializers;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class OneTimePasswordEntity : AggregateEntity, IRealmScopedEntity
{
  public int OneTimePasswordId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }
  public Guid Id { get; private set; }

  public UserEntity? User { get; private set; }
  public int? UserId { get; private set; }

  public string PasswordHash { get; private set; } = string.Empty;

  public DateTime? ExpiresOn { get; private set; }
  public int? MaximumAttempts { get; private set; }

  public int AttemptCount { get; private set; }
  public bool HasValidationSucceeded { get; private set; }
  public DateTime? ValidationSucceededOn { get; private set; }

  public string? CustomAttributes { get; private set; }

  public OneTimePasswordEntity(OneTimePasswordId oneTimePasswordId, int? realmId, int? userId, OneTimePasswordCreated @event)
    : base(oneTimePasswordId.StreamId, @event)
  {
    RealmId = realmId;
    Id = oneTimePasswordId.EntityId;

    UserId = userId;

    PasswordHash = @event.PasswordHash;

    ExpiresOn = @event.ExpiresOn?.AsUniversalTime();
    MaximumAttempts = @event.MaximumAttempts;

    if (@event.CustomAttributes is not null)
    {
      CustomAttributes = CustomAttributesSerializer.Serialize(@event.CustomAttributes);
    }
  }

  private OneTimePasswordEntity() : base()
  {
  }

  public void Apply(OneTimePasswordValidationFailed @event)
  {
    base.Apply(@event);

    AttemptCount++;
  }

  public void Apply(OneTimePasswordValidationSucceeded @event)
  {
    base.Apply(@event);

    AttemptCount++;
    HasValidationSucceeded = true;
    ValidationSucceededOn = @event.OccurredOn.AsUniversalTime();

    if (@event.CustomAttributes is not null)
    {
      MergeCustomAttributes(@event.CustomAttributes);
    }
  }

  public override IReadOnlyCollection<ActorId> GetActorIds()
  {
    HashSet<ActorId> actorIds = new(base.GetActorIds());
    if (Realm is not null)
    {
      actorIds.AddRange(Realm.GetActorIds());
    }
    if (User is not null)
    {
      actorIds.AddRange(User.GetActorIds());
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
}
