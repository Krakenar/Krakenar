using Krakenar.Core.Actors;
using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Sessions.Events;
using Krakenar.Core.Users;

namespace Krakenar.Core.Sessions;

public sealed class Session : AggregateRoot, IEntityProvider
{
  public const string EntityType = "Session";

  public new SessionId Id => new(base.Id);
  public StreamId StreamId => Id.StreamId;
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  private UserId? _userId = null;
  public UserId UserId => _userId ?? throw new InvalidOperationException("The session has not been initialized.");

  public string? SecretHash { get; private set; }
  public bool IsPersistent => SecretHash is not null;

  public bool IsActive { get; private set; }

  private readonly Dictionary<Identifier, CustomAttributeValue> _customAttributes = [];
  public IReadOnlyDictionary<Identifier, CustomAttributeValue> CustomAttributes => _customAttributes.AsReadOnly();

  public Session() : base()
  {
  }

  public Session(
    SessionId sessionId,
    User user,
    Password? secret = null,
    IReadOnlyDictionary<Identifier, CustomAttributeValue>? customAttributes = null,
    DateTime? createdOn = null,
    ActingParty? party = null) : base(sessionId.StreamId)
  {
    RealmMismatchException.ThrowIfMismatch(this, user);

    Raise(new SessionCreated(user.Id, secret?.Encode(), customAttributes), createdOn, party);
  }
  private void Handle(SessionCreated @event)
  {
    _userId = @event.UserId;

    SecretHash = @event.SecretHash;

    IsActive = true;

    if (@event.CustomAttributes is not null)
    {
      _customAttributes.Clear();
      foreach (KeyValuePair<Identifier, CustomAttributeValue> customAttribute in @event.CustomAttributes)
      {
        _customAttributes[customAttribute.Key] = customAttribute.Value;
      }
    }
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new SessionDeleted(), deletedOn, party);
    }
  }

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);

  public void Renew(
    Password secret,
    IReadOnlyDictionary<Identifier, CustomAttributeValue>? customAttributes = null,
    DateTime? renewedOn = null,
    ActingParty? party = null)
  {
    if (!IsActive)
    {
      throw new SessionIsNotActiveException(this);
    }
    if (!IsPersistent)
    {
      throw new SessionIsNotPersistentException(this);
    }

    string secretHash = secret.Encode();
    if (SecretHash != secretHash)
    {
      Raise(new SessionRenewed(secretHash, customAttributes), renewedOn, party);
    }
  }
  private void Handle(SessionRenewed @event)
  {
    SecretHash = @event.SecretHash;

    if (@event.CustomAttributes is not null)
    {
      foreach (KeyValuePair<Identifier, CustomAttributeValue> customAttribute in @event.CustomAttributes)
      {
        _customAttributes[customAttribute.Key] = customAttribute.Value;
      }
    }
  }

  public void SignOut(DateTime? signedOutOn = null, ActingParty? party = null)
  {
    if (IsActive)
    {
      Raise(new SessionSignedOut(), signedOutOn, party);
    }
  }
  private void Handle(SessionSignedOut _)
  {
    IsActive = false;
  }
}
