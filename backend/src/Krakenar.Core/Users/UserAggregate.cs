using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Users.Events;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Users;

public sealed class UserAggregate : EventSourcing.AggregateRoot, IEntityProvider2
{
  public const string EntityType = "User";

  public new UserId Id => new(base.Id);
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  private UniqueName? _uniqueName = null;
  public UniqueName UniqueName => _uniqueName ?? throw new InvalidOperationException("The user has not been initialized.");

  public string? PasswordHash { get; private set; }
  public bool HasPassword => PasswordHash is not null;

  public bool IsDisabled { get; private set; }

  public bool IsConfirmed { get; private set; }

  public string? FullName { get; private set; }

  public UserAggregate(UserId userId, UniqueName uniqueName, Password? password = null, DateTime? createdOn = null, ActingParty? party = null)
    : base(userId.StreamId)
  {
    Raise(new UserCreated2(uniqueName, password?.Encode()), createdOn, party);
  }
  private void Handle(UserCreated2 @event)
  {
    _uniqueName = @event.UniqueName;

    PasswordHash = @event.PasswordHash;
  }

  public void ChangePassword(Password password, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (IsDisabled)
    {
      throw new UserIsDisabledException(this);
    }
    if (!HasPassword)
    {
      throw new UserHasNoPasswordException(this);
    }

    string passwordHash = password.Encode();
    if (PasswordHash != passwordHash)
    {
      Raise(new UserPasswordChanged2(passwordHash), changedOn, party);
    }
  }
  private void Handle(UserPasswordChanged2 @event)
  {
    PasswordHash = @event.PasswordHash;
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new UserDeleted(), deletedOn, party);
    }
  }

  public void Disable(DateTime? disabledOn = null, ActingParty? party = null)
  {
    if (!IsDisabled)
    {
      Raise(new UserDisabled2(), disabledOn, party);
    }
  }
  private void Handle(UserDisabled2 _)
  {
    IsDisabled = true;
  }

  public void Enable(DateTime? disabledOn = null, ActingParty? party = null)
  {
    if (IsDisabled)
    {
      Raise(new UserEnabled2(), disabledOn, party);
    }
  }
  private void Handle(UserEnabled2 _)
  {
    IsDisabled = false;
  }

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);

  public void RemovePassword(DateTime? removedOn = null, ActingParty? party = null)
  {
    if (HasPassword)
    {
      Raise(new UserPasswordRemoved(), removedOn, party);
    }
  }
  private void Handle(UserPasswordRemoved _)
  {
    PasswordHash = null;
  }

  public void ResetPassword(Password password, DateTime? resetOn = null, ActingParty? party = null)
  {
    if (IsDisabled)
    {
      throw new UserIsDisabledException(this);
    }

    string passwordHash = password.Encode();
    if (PasswordHash != passwordHash)
    {
      Raise(new UserPasswordReset2(passwordHash), resetOn, party);
    }
  }
  private void Handle(UserPasswordReset2 @event)
  {
    PasswordHash = @event.PasswordHash;
  }

  public void SetPassword(Password password, DateTime? setOn = null, ActingParty? party = null)
  {
    string passwordHash = password.Encode();
    if (PasswordHash != passwordHash)
    {
      Raise(new UserPasswordSet(passwordHash), setOn, party);
    }
  }
  private void Handle(UserPasswordSet @event)
  {
    PasswordHash = @event.PasswordHash;
  }

  public void SetUniqueName(UniqueName uniqueName, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (!UniqueName.Equals(uniqueName))
    {
      Raise(new UserUniqueNameChanged2(uniqueName), changedOn, party);
    }
  }
  private void Handle(UserUniqueNameChanged2 @event)
  {
    _uniqueName = @event.UniqueName;
  }

  public override string ToString() => $"{FullName ?? UniqueName.Value} | {base.ToString()}";
}
