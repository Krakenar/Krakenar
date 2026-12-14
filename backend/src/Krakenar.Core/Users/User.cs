using Krakenar.Contracts;
using Krakenar.Core.Actors;
using Krakenar.Core.Contacts;
using Krakenar.Core.Localization;
using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.Core.Users.Events;
using TimeZone = Krakenar.Core.Localization.TimeZone;

namespace Krakenar.Core.Users;

public sealed class User : AggregateRoot, IEntityProvider
{
  public const string EntityType = "User";

  public new UserId Id => new(base.Id);
  public StreamId StreamId => Id.StreamId;
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  private UniqueName? _uniqueName = null;
  public UniqueName UniqueName => _uniqueName ?? throw new InvalidOperationException("The user has not been initialized.");

  public string? PasswordHash { get; private set; }
  public bool HasPassword => PasswordHash is not null;

  public bool IsDisabled { get; private set; }

  public Address? Address { get; private set; }
  public Email? Email { get; private set; }
  public Phone? Phone { get; private set; }
  public bool IsConfirmed => (Address is not null && Address.IsVerified) || (Email is not null && Email.IsVerified) || (Phone is not null && Phone.IsVerified);

  public PersonName? FirstName { get; private set; }
  public PersonName? MiddleName { get; private set; }
  public PersonName? LastName { get; private set; }
  public string? FullName { get; private set; }
  public PersonName? Nickname { get; private set; }

  public Birthdate? Birthdate { get; private set; }
  public Gender? Gender { get; private set; }
  public Locale? Locale { get; private set; }
  public TimeZone? TimeZone { get; private set; }

  public Url? Picture { get; private set; }
  public Url? Profile { get; private set; }
  public Url? Website { get; private set; }

  private readonly Dictionary<Identifier, CustomAttributeValue> _customAttributes = [];
  public IReadOnlyDictionary<Identifier, CustomAttributeValue> CustomAttributes => _customAttributes.AsReadOnly();

  private readonly Dictionary<Identifier, CustomIdentifierValue> _customIdentifiers = [];
  public IReadOnlyDictionary<Identifier, CustomIdentifierValue> CustomIdentifiers => _customIdentifiers.AsReadOnly();

  private readonly HashSet<RoleId> _roleIds = [];
  public IReadOnlySet<RoleId> RoleIds => _roleIds.AsReadOnly();

  public User() : base()
  {
  }

  public User(UserId userId, UniqueName uniqueName, Password? password = null, DateTime? createdOn = null, ActingParty? party = null)
    : base(userId.StreamId)
  {
    Raise(new UserCreated(uniqueName, password?.Encode()), createdOn, party);
  }
  private void Handle(UserCreated @event)
  {
    _uniqueName = @event.UniqueName;

    PasswordHash = @event.PasswordHash;
  }

  public void Assign(Role role, DateTime? assignedOn = null, ActingParty? party = null)
  {
    RealmMismatchException.ThrowIfMismatch(this, role);

    if (!HasRole(role))
    {
      Raise(new UserRoleAssigned(role.Id), assignedOn, party);
    }
  }
  private void Handle(UserRoleAssigned @event)
  {
    _roleIds.Add(@event.RoleId);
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
      Raise(new UserPasswordChanged(passwordHash), changedOn, party);
    }
  }
  private void Handle(UserPasswordChanged @event)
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
      Raise(new UserDisabled(), disabledOn, party);
    }
  }
  private void Handle(UserDisabled _)
  {
    IsDisabled = true;
  }

  public void Enable(DateTime? disabledOn = null, ActingParty? party = null)
  {
    if (IsDisabled)
    {
      Raise(new UserEnabled(), disabledOn, party);
    }
  }
  private void Handle(UserEnabled _)
  {
    IsDisabled = false;
  }

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);

  public bool HasRole(Role role) => HasRole(role.Id);
  public bool HasRole(RoleId roleId) => _roleIds.Contains(roleId);

  public void RemoveIdentifier(Identifier key, DateTime? removedOn = null, ActingParty? party = null)
  {
    if (_customIdentifiers.ContainsKey(key))
    {
      Raise(new UserIdentifierRemoved(key), removedOn, party);
    }
  }
  private void Handle(UserIdentifierRemoved @event)
  {
    _customIdentifiers.Remove(@event.Key);
  }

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
      Raise(new UserPasswordReset(passwordHash), resetOn, party);
    }
  }
  private void Handle(UserPasswordReset @event)
  {
    PasswordHash = @event.PasswordHash;
  }

  public void SetAddress(Address? address, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (!Equals(Address, address))
    {
      Raise(new UserAddressChanged(address), changedOn, party);
    }
  }
  private void Handle(UserAddressChanged @event)
  {
    Address = @event.Address;
  }

  public void SetEmail(Email? email, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (!Equals(Email, email))
    {
      Raise(new UserEmailChanged(email), changedOn, party);
    }
  }
  private void Handle(UserEmailChanged @event)
  {
    Email = @event.Email;
  }

  public void SetIdentifier(Identifier key, CustomIdentifierValue value, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (!_customIdentifiers.TryGetValue(key, out CustomIdentifierValue? existingValue) || !Equals(existingValue, value))
    {
      Raise(new UserIdentifierChanged(key, value), changedOn, party);
    }
  }
  private void Handle(UserIdentifierChanged @event)
  {
    _customIdentifiers[@event.Key] = @event.Value;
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

  public void SetPhone(Phone? phone, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (!Equals(Phone, phone))
    {
      Raise(new UserPhoneChanged(phone), changedOn, party);
    }
  }
  private void Handle(UserPhoneChanged @event)
  {
    Phone = @event.Phone;
  }

  public void SetUniqueName(UniqueName uniqueName, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (!Equals(UniqueName, uniqueName))
    {
      Raise(new UserUniqueNameChanged(uniqueName), changedOn, party);
    }
  }
  private void Handle(UserUniqueNameChanged @event)
  {
    _uniqueName = @event.UniqueName;
  }

  public void Unassign(Role role, DateTime? unassignedOn = null, ActingParty? party = null)
  {
    RealmMismatchException.ThrowIfMismatch(this, role);

    if (HasRole(role))
    {
      Raise(new UserRoleUnassigned(role.Id), unassignedOn, party);
    }
  }
  private void Handle(UserRoleUnassigned @event)
  {
    _roleIds.Remove(@event.RoleId);
  }

  public void Update(
    Optional<PersonName>? firstName,
    Optional<PersonName>? middleName,
    Optional<PersonName>? lastName,
    Optional<PersonName>? nickname,
    Optional<Birthdate>? birthdate,
    Optional<Gender>? gender,
    Optional<Locale>? locale,
    Optional<TimeZone>? timeZone,
    Optional<Url>? picture,
    Optional<Url>? profile,
    Optional<Url>? website,
    IReadOnlyDictionary<Identifier, CustomAttributeValue>? customAttributes,
    DateTime? updatedOn = null,
    ActingParty? party = null)
  {
    UserUpdated @event = new(
      firstName is null || Equals(FirstName, firstName) ? null : firstName,
      middleName is null || Equals(MiddleName, middleName) ? null : middleName,
      lastName is null || Equals(LastName, lastName) ? null : lastName,
      nickname is null || Equals(Nickname, nickname) ? null : nickname,
      birthdate is null || Equals(Birthdate, birthdate) ? null : birthdate,
      gender is null || Equals(Gender, gender) ? null : gender,
      locale is null || Equals(Locale, locale) ? null : locale,
      timeZone is null || Equals(TimeZone, timeZone) ? null : timeZone,
      picture is null || Equals(Picture, picture) ? null : picture,
      profile is null || Equals(Profile, profile) ? null : profile,
      website is null || Equals(Website, website) ? null : website,
      customAttributes is null || CustomAttributesHelper.AreEqual(CustomAttributes, customAttributes) ? null : customAttributes);

    if (@event.HasChanges)
    {
      Raise(@event, updatedOn, party);
    }
  }
  private void Handle(UserUpdated @event)
  {
    if (@event.FirstName is not null)
    {
      FirstName = @event.FirstName.Value;
    }
    if (@event.MiddleName is not null)
    {
      MiddleName = @event.MiddleName.Value;
    }
    if (@event.LastName is not null)
    {
      LastName = @event.LastName.Value;
    }
    FullName = PersonName.BuildFullName(FirstName?.Value, MiddleName?.Value, LastName?.Value);
    if (@event.Nickname is not null)
    {
      Nickname = @event.Nickname.Value;
    }

    if (@event.Birthdate is not null)
    {
      Birthdate = @event.Birthdate.Value;
    }
    if (@event.Gender is not null)
    {
      Gender = @event.Gender.Value;
    }
    if (@event.Locale is not null)
    {
      Locale = @event.Locale.Value;
    }
    if (@event.TimeZone is not null)
    {
      TimeZone = @event.TimeZone.Value;
    }

    if (@event.Picture is not null)
    {
      Picture = @event.Picture.Value;
    }
    if (@event.Profile is not null)
    {
      Profile = @event.Profile.Value;
    }
    if (@event.Website is not null)
    {
      Website = @event.Website.Value;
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

  public override string ToString() => $"{FullName ?? UniqueName.Value} | {base.ToString()}";
}
