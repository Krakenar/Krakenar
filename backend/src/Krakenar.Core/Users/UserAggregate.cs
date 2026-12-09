using Krakenar.Core.Passwords;
using Krakenar.Core.Users.Events;

namespace Krakenar.Core.Users;

public sealed class UserAggregate : EventSourcing.AggregateRoot
{
  public new UserId Id => new(base.Id);

  private UniqueName? _uniqueName = null;
  public UniqueName UniqueName => _uniqueName ?? throw new InvalidOperationException("The user has not been initialized.");

  private Password? _password = null;
  public bool HasPassword => _password is not null;

  public bool IsDisabled { get; private set; }

  public string? FullName { get; private set; }

  public UserAggregate(UniqueName uniqueName, Password? password = null, DateTime? createdOn = null, EventSourcing.ActingParty? party = null)
  {
    Raise(new UserCreated2(uniqueName, password), createdOn, party);
  }
  private void Handle(UserCreated2 @event)
  {
    _uniqueName = @event.UniqueName;

    _password = @event.Password;
  }

  public void ChangePassword(Password password, DateTime? changedOn = null, EventSourcing.ActingParty? party = null)
  {
    if (IsDisabled)
    {
      throw new UserIsDisabledException(this);
    }
    if (!HasPassword)
    {
      throw new UserHasNoPasswordException(this);
    }

    if (!password.Equals(_password)) // TODO(fpion): refactor
    {
      Raise(new UserPasswordChanged2(password), changedOn, party);
    }
  }
  private void Handle(UserPasswordChanged2 @event)
  {
    _password = @event.Password;
  }

  public void Delete(DateTime? deletedOn = null, EventSourcing.ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new UserDeleted(), deletedOn, party);
    }
  }

  public void Disable(DateTime? disabledOn = null, EventSourcing.ActingParty? party = null)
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

  public void Enable(DateTime? disabledOn = null, EventSourcing.ActingParty? party = null)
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

  public void RemovePassword(DateTime? removedOn = null, EventSourcing.ActingParty? party = null)
  {
    if (HasPassword)
    {
      Raise(new UserPasswordRemoved(), removedOn, party);
    }
  }
  private void Handle(UserPasswordRemoved _)
  {
    _password = null;
  }

  public void ResetPassword(Password password, DateTime? resetOn = null, EventSourcing.ActingParty? party = null)
  {
    if (IsDisabled)
    {
      throw new UserIsDisabledException(this);
    }

    if (!password.Equals(_password)) // TODO(fpion): refactor
    {
      Raise(new UserPasswordReset2(password), resetOn, party);
    }
  }
  private void Handle(UserPasswordReset2 @event)
  {
    _password = @event.Password;
  }

  public void SetPassword(Password password, DateTime? setOn = null, EventSourcing.ActingParty? party = null)
  {
    if (!password.Equals(_password)) // TODO(fpion): refactor
    {
      Raise(new UserPasswordSet(password), setOn, party);
    }
  }
  private void Handle(UserPasswordSet @event)
  {
    _password = @event.Password;
  }

  public void SetUniqueName(UniqueName uniqueName, DateTime? changedOn = null, EventSourcing.ActingParty? party = null)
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
