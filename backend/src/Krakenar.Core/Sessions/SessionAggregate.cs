using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Sessions.Events;
using Krakenar.Core.Users;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Sessions;

public sealed class SessionAggregate : EventSourcing.AggregateRoot, IEntityProvider2
{
  public const string EntityType = "Session";

  public new SessionId Id => new(base.Id);
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  private UserId? _userId = null;
  public UserId UserId => _userId ?? throw new InvalidOperationException("The session has not been initialized.");

  public string? SecretHash { get; private set; }
  public bool IsPersistent => SecretHash is not null;

  public bool IsActive { get; private set; }

  // TODO(fpion): CustomAttributes

  public SessionAggregate(UserAggregate user, Password? secret = null, DateTime? createdOn = null, ActingParty? party = null) // TODO(fpion): ID
  {
    // TODO(fpion): realm check

    Raise(new SessionCreated2(user.Id, secret?.Encode()), createdOn, party);
  }
  private void Handle(SessionCreated2 @event)
  {
    _userId = @event.UserId;

    SecretHash = @event.SecretHash;

    IsActive = true;
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new SessionDeleted(), deletedOn, party);
    }
  }

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);

  public void Renew(Password secret, DateTime? renewedOn = null, ActingParty? party = null)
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
      Raise(new SessionRenewed2(secretHash), renewedOn, party);
    }
  }
  private void Handle(SessionRenewed2 @event)
  {
    SecretHash = @event.SecretHash;
  }

  public void SignOut(DateTime? signedOutOn = null, ActingParty? party = null)
  {
    if (IsActive)
    {
      Raise(new SessionSignedOut2(), signedOutOn, party);
    }
  }
  private void Handle(SessionSignedOut2 _)
  {
    IsActive = false;
  }
}
