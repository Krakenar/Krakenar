using Krakenar.Contracts;
using Krakenar.Core.Actors;
using Krakenar.Core.Contacts;
using Krakenar.Core.Localization;
using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.Core.Users.Events;
using Logitar;
using TimeZone = Krakenar.Core.Localization.TimeZone;

namespace Krakenar.Core.Users;

public class User : AggregateRoot, IEntityProvider
{
  public const string EntityType = "User";

  public int UserId { get; private set; }
  public override string EntityId { get; protected set; } = string.Empty;

  public Realm? Realm { get; private set; }
  public int? RealmId { get; private set; }

  public Guid Id { get; private set; }
  public override long Version { get; protected set; }

  public string UniqueName { get; private set; } = string.Empty;
  public string UniqueNameNormalized { get; private set; } = string.Empty;

  public string? PasswordHash { get; private set; }
  public bool HasPassword => PasswordHash is not null;
  public string? PasswordChangedBy { get; private set; }
  public DateTime? PasswordChangedOn { get; private set; }

  public string? DisabledBy { get; private set; }
  public DateTime? DisabledOn { get; private set; }
  public bool IsDisabled => DisabledOn.HasValue;

  public string? AddressStreet { get; private set; }
  public string? AddressLocality { get; private set; }
  public string? AddressPostalCode { get; private set; }
  public string? AddressRegion { get; private set; }
  public string? AddressCountry { get; private set; }
  public string? AddressFormatted { get; private set; }
  public string? AddressVerifiedBy { get; private set; }
  public DateTime? AddressVerifiedOn { get; private set; }
  public bool IsAddressVerified => AddressVerifiedOn.HasValue;

  public string? EmailAddress { get; private set; }
  public string? EmailAddressNormalized { get; private set; }
  public string? EmailVerifiedBy { get; private set; }
  public DateTime? EmailVerifiedOn { get; private set; }
  public bool IsEmailVerified => EmailVerifiedOn.HasValue;

  public string? PhoneCountryCode { get; private set; }
  public string? PhoneNumber { get; private set; }
  public string? PhoneExtension { get; private set; }
  public string? PhoneE164Formatted { get; private set; }
  public string? PhoneVerifiedBy { get; private set; }
  public DateTime? PhoneVerifiedOn { get; private set; }
  public bool IsPhoneVerified => PhoneVerifiedOn.HasValue;

  public bool IsConfirmed => IsAddressVerified || IsEmailVerified || IsPhoneVerified;

  public string? FirstName { get; private set; }
  public string? MiddleName { get; private set; }
  public string? LastName { get; private set; }
  public string? FullName { get; private set; }
  public string? Nickname { get; private set; }

  public DateTime? Birthdate { get; private set; }
  public string? Gender { get; private set; }
  public string? Locale { get; private set; }
  public string? TimeZone { get; private set; }

  public string? Picture { get; private set; }
  public string? Profile { get; private set; }
  public string? Website { get; private set; }

  public DateTime? AuthenticatedOn { get; private set; }
  public bool HasAuthenticated => AuthenticatedOn.HasValue;

  public string? CustomAttributes { get; private set; }
  public List<UserIdentifier> CustomIdentifiers { get; private set; } = [];
  public List<Role> Roles { get; private set; } = [];

  public override string? CreatedBy { get; protected set; }
  public override DateTime CreatedOn { get; protected set; }

  public override string? UpdatedBy { get; protected set; }
  public override DateTime UpdatedOn { get; protected set; }

  public User(UniqueName uniqueName, Realm? realm = null, Guid? id = null, DateTime? createdOn = null, ActingParty? party = null)
  {
    Realm = realm;
    RealmId = realm?.RealmId;

    Id = id ?? Guid.NewGuid();

    UniqueName = uniqueName.Value;
    UniqueNameNormalized = uniqueName.Normalized;

    EntityId = new EntityId(EntityType, Id, Realm?.Id).ToString();
    Record(new UserCreated(Realm?.Id, UniqueName), createdOn, party);
  }

  private User()
  {
  }

  public virtual void Assign(Role role, DateTime? assignedOn = null, ActingParty? party = null)
  {
    if (role.RealmId != RealmId)
    {
      throw new RealmMismatchException(RealmId, role.RealmId, nameof(role));
    }

    if (!Roles.Contains(role))
    {
      Roles.Add(role);
      Record(new UserRoleAssigned(role.Id), assignedOn, party);
    }
  }

  public virtual void Authenticate(DateTime? authenticatedOn = null)
  {
    if (IsDisabled)
    {
      throw new UserIsDisabledException(GetEntityId().RealmId, Id);
    }

    AuthenticatedOn = (authenticatedOn ?? DateTime.Now).AsUniversalTime();
  }

  public virtual void ChangePassword(Password password, DateTime? changedOn = null, ActingParty? party = null)
  {
    UserPasswordChanged @event = new(password.Encode());
    Record(@event, changedOn, party);

    PasswordHash = @event.PasswordHash;
    PasswordChangedBy = @event.Subject ?? @event.Principal;
    PasswordChangedOn = @event.OccurredOn.AsUniversalTime();
  }

  public virtual void Disable(DateTime? disabledOn = null, ActingParty? party = null)
  {
    if (!IsDisabled)
    {
      UserDisabled @event = new();
      Record(@event, disabledOn, party);

      DisabledBy = @event.Subject ?? @event.Principal;
      DisabledOn = @event.OccurredOn.AsUniversalTime();
    }
  }

  public virtual void Enable(DateTime? enabledOn = null, ActingParty? party = null)
  {
    if (IsDisabled)
    {
      UserEnabled @event = new();
      Record(@event, enabledOn, party);

      DisabledBy = null;
      DisabledOn = null;
    }
  }

  public virtual EntityId GetEntityId() => Core.EntityId.Parse(EntityId, EntityType);

  public virtual void RemoveIdentifier(Identifier key, DateTime? removedOn = null, ActingParty? party = null)
  {
    UserIdentifier? identifier = CustomIdentifiers.SingleOrDefault(identifier => identifier.Key == key.Value);
    if (identifier is not null)
    {
      UserIdentifierChanged @event = new(key.Value, new Change<string>(identifier.Value, New: null));
      Record(@event, removedOn, party);

      CustomIdentifiers.Remove(identifier);
    }
  }

  public virtual void ResetPassword(Password password, DateTime? resetOn = null, ActingParty? party = null)
  {
    UserPasswordReset @event = new(password.Encode());
    Record(@event, resetOn, party);

    PasswordHash = @event.PasswordHash;
    PasswordChangedBy = @event.Subject ?? @event.Principal;
    PasswordChangedOn = @event.OccurredOn.AsUniversalTime();
  }

  public virtual void SetAddress(Address? address, DateTime? changedOn = null, ActingParty? party = null)
  {
    bool isAddressVerified = address?.IsVerified ?? false;
    if (AddressStreet != address?.Street || AddressLocality != address?.Locality || AddressPostalCode != address?.PostalCode
      || AddressRegion != address?.Region || AddressCountry != address?.Country || IsAddressVerified != isAddressVerified)
    {
      UserAddressChanged @event = new(
        new Change<string>(AddressStreet, address?.Street),
        new Change<string>(AddressLocality, address?.Locality),
        new Change<string>(AddressPostalCode, address?.PostalCode),
        new Change<string>(AddressRegion, address?.Region),
        new Change<string>(AddressCountry, address?.Country),
        new Change<bool>(IsAddressVerified, isAddressVerified));
      Record(@event, changedOn, party);

      AddressStreet = address?.Street;
      AddressLocality = address?.Locality;
      AddressPostalCode = address?.PostalCode;
      AddressRegion = address?.Region;
      AddressCountry = address?.Country;
      AddressFormatted = address?.ToString();
      AddressVerifiedBy = isAddressVerified ? (@event.Subject ?? @event.Principal) : null;
      AddressVerifiedOn = isAddressVerified ? @event.OccurredOn.AsUniversalTime() : null;
    }
  }

  public virtual void SetEmail(Email? email, DateTime? changedOn = null, ActingParty? party = null)
  {
    bool isEmailVerified = email?.IsVerified ?? false;
    if (EmailAddress != email?.Address || IsEmailVerified != isEmailVerified)
    {
      UserEmailChanged @event = new(new Change<string>(EmailAddress, email?.Address), new Change<bool>(IsEmailVerified, isEmailVerified));
      Record(@event, changedOn, party);

      EmailAddress = email?.Address;
      EmailAddressNormalized = email?.Normalized;
      EmailVerifiedBy = isEmailVerified ? (@event.Subject ?? @event.Principal) : null;
      EmailVerifiedOn = isEmailVerified ? @event.OccurredOn.AsUniversalTime() : null;
    }
  }

  public virtual void SetIdentifier(CustomIdentifier identifier, DateTime? changedOn = null, ActingParty? party = null)
  {
    UserIdentifier? existingIdentifier = CustomIdentifiers.SingleOrDefault(x => x.Key == identifier.Key.Value);
    if (existingIdentifier is null || existingIdentifier.Value != identifier.Value)
    {
      UserIdentifierChanged @event = new(identifier.Key.Value, new Change<string>(existingIdentifier?.Value, identifier.Value));
      Record(@event, changedOn, party);

      if (existingIdentifier is null)
      {
        existingIdentifier = new UserIdentifier(this, identifier);
        CustomIdentifiers.Add(existingIdentifier);
      }
      else
      {
        existingIdentifier.Update(identifier);
      }
    }
  }

  public virtual void SetPhone(Phone? phone, DateTime? changedOn = null, ActingParty? party = null)
  {
    bool isPhoneVerified = phone?.IsVerified ?? false;
    if (PhoneCountryCode != phone?.CountryCode || PhoneNumber != phone?.Number || PhoneExtension != phone?.Extension || IsPhoneVerified != isPhoneVerified)
    {
      UserPhoneChanged @event = new(
        new Change<string>(PhoneCountryCode, phone?.CountryCode),
        new Change<string>(PhoneNumber, phone?.Number),
        new Change<string>(PhoneExtension, phone?.Extension),
        new Change<bool>(IsPhoneVerified, isPhoneVerified));
      Record(@event, changedOn, party);

      PhoneCountryCode = phone?.CountryCode;
      PhoneNumber = phone?.Number;
      PhoneExtension = phone?.Extension;
      PhoneE164Formatted = phone?.FormatToE164();
      PhoneVerifiedBy = isPhoneVerified ? (@event.Subject ?? @event.Principal) : null;
      PhoneVerifiedOn = isPhoneVerified ? @event.OccurredOn.AsUniversalTime() : null;
    }
  }

  public virtual void SetUniqueName(UniqueName uniqueName, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (UniqueName != uniqueName.Value)
    {
      UserUniqueNameChanged @event = new(new Change<string>(UniqueName, uniqueName.Value));
      UniqueName = uniqueName.Value;
      UniqueNameNormalized = uniqueName.Normalized;

      Record(@event, changedOn, party);
    }
  }

  public virtual void Unassign(Role role, DateTime? unassignedOn = null, ActingParty? party = null)
  {
    if (role.RealmId != RealmId)
    {
      throw new RealmMismatchException(RealmId, role.RealmId, nameof(role));
    }

    if (Roles.Remove(role))
    {
      Record(new UserRoleUnassigned(role.Id), unassignedOn, party);
    }
  }

  public virtual void Update(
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
    IEnumerable<CustomAttribute>? customAttributes,
    DateTime? updatedOn = null,
    ActingParty? party = null)
  {
    UserUpdated @event = new();
    bool hasFullNameChanged = false;

    if (firstName is not null)
    {
      if (FirstName != firstName.Value?.Value)
      {
        @event.FirstName = new Change<string>(FirstName, firstName.Value?.Value);
        FirstName = firstName.Value?.Value;
        hasFullNameChanged = true;
      }
    }

    if (middleName is not null)
    {
      if (MiddleName != middleName.Value?.Value)
      {
        @event.MiddleName = new Change<string>(MiddleName, middleName.Value?.Value);
        MiddleName = middleName.Value?.Value;
        hasFullNameChanged = true;
      }
    }

    if (lastName is not null)
    {
      if (LastName != lastName.Value?.Value)
      {
        @event.LastName = new Change<string>(LastName, lastName.Value?.Value);
        LastName = lastName.Value?.Value;
        hasFullNameChanged = true;
      }
    }

    if (nickname is not null)
    {
      if (Nickname != nickname.Value?.Value)
      {
        @event.Nickname = new Change<string>(Nickname, nickname.Value?.Value);
        Nickname = nickname.Value?.Value;
        hasFullNameChanged = true;
      }
    }

    if (hasFullNameChanged)
    {
      FullName = PersonName.BuildFullName(FirstName, MiddleName, LastName);
    }

    if (birthdate is not null && Birthdate != birthdate.Value?.Value)
    {
      @event.Birthdate = new Change<DateTime?>(Birthdate, birthdate.Value?.Value);
      Birthdate = birthdate.Value?.Value.AsUniversalTime();
    }

    if (gender is not null)
    {
      if (Gender != gender.Value?.Value)
      {
        @event.Gender = new Change<string>(Gender, gender.Value?.Value);
        Gender = gender.Value?.Value;
      }
    }

    if (locale is not null)
    {
      if (Locale != locale.Value?.Code)
      {
        @event.Locale = new Change<string>(Locale, locale.Value?.Code);
        Locale = locale.Value?.Code;
      }
    }

    if (timeZone is not null)
    {
      if (TimeZone != timeZone.Value?.Id)
      {
        @event.TimeZone = new Change<string>(TimeZone, timeZone.Value?.Id);
        TimeZone = timeZone.Value?.Id;
      }
    }

    if (picture is not null)
    {
      if (Picture != picture.Value?.Value)
      {
        @event.Picture = new Change<string>(Picture, picture.Value?.Value);
        Picture = picture.Value?.Value;
      }
    }

    if (profile is not null)
    {
      if (Profile != profile.Value?.Value)
      {
        @event.Profile = new Change<string>(Profile, profile.Value?.Value);
        Profile = profile.Value?.Value;
      }
    }

    if (website is not null)
    {
      if (Website != website.Value?.Value)
      {
        @event.Website = new Change<string>(Website, website.Value?.Value);
        Website = website.Value?.Value;
      }
    }

    if (customAttributes is not null)
    {
      IReadOnlyDictionary<string, string> old = CustomAttributesHelper.Decode(CustomAttributes);
      IReadOnlyDictionary<string, string> @new = CustomAttributesHelper.ToDictionary(customAttributes);
      if (!CustomAttributesHelper.AreEqual(old, @new))
      {
        @event.CustomAttributes = new Change<IReadOnlyDictionary<string, string>>(old, @new);
        CustomAttributes = CustomAttributesHelper.Encode(@new);
      }
    }

    if (@event.HasChanges)
    {
      Record(@event, updatedOn, party);
    }
  }

  public override string ToString() => $"{FullName ?? UniqueName} | {base.ToString()}";
}
