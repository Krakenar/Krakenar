using Krakenar.Contracts;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.Core.Users.Events;
using Logitar;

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
  public string? PasswordChangedBy { get; private set; }
  public DateTime? PasswordChangedOn { get; private set; }

  public bool IsDisabled { get; private set; }
  public string? DisabledBy { get; private set; }
  public DateTime? DisabledOn { get; private set; }

  public string? AddressStreet { get; private set; }
  public string? AddressLocality { get; private set; }
  public string? AddressPostalCode { get; private set; }
  public string? AddressRegion { get; private set; }
  public string? AddressCountry { get; private set; }
  public string? AddressFormatted { get; private set; }
  public string? AddressVerifiedBy { get; private set; }
  public DateTime? AddressVerifiedOn { get; private set; }

  public string? EmailAddress { get; private set; }
  public string? EmailAddressNormalized { get; private set; }
  public string? EmailVerifiedBy { get; private set; }
  public DateTime? EmailVerifiedOn { get; private set; }

  public string? PhoneCountryCode { get; private set; }
  public string? PhoneNumber { get; private set; }
  public string? PhoneExtension { get; private set; }
  public string? PhoneE164Formatted { get; private set; }
  public string? PhoneVerifiedBy { get; private set; }
  public DateTime? PhoneVerifiedOn { get; private set; }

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

  public string? CustomAttributes { get; private set; }
  public List<UserIdentifier> CustomIdentifiers { get; private set; } = [];
  public List<Role> Roles { get; private set; } = [];

  public override string? CreatedBy { get; protected set; }
  public override DateTime CreatedOn { get; protected set; }

  public override string? UpdatedBy { get; protected set; }
  public override DateTime UpdatedOn { get; protected set; }

  public User(string uniqueName, Realm? realm = null, Guid? id = null, DateTime? createdOn = null, ActingParty? party = null)
  {
    Realm = realm;
    RealmId = realm?.RealmId;

    Id = id ?? Guid.NewGuid();

    UniqueName = uniqueName.Trim();
    UniqueNameNormalized = UniqueName.ToUpperInvariant();

    EntityId = GetEntityId().ToString();
    Record(new UserCreated(Realm?.Id, UniqueName), createdOn, party);
  }

  private User()
  {
  }

  public virtual void Assign(Role role, DateTime? assignedOn = null, ActingParty? party = null)
  {
    if (!Roles.Contains(role))
    {
      Roles.Add(role);
      Record(new UserRoleAssigned(role.Id), assignedOn, party);
    }
  }

  public virtual void Disable(DateTime? disabledOn = null, ActingParty? party = null)
  {
    if (!IsDisabled)
    {
      UserDisabled @event = new();
      Record(@event, disabledOn, party);

      IsDisabled = true;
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

      IsDisabled = false;
      DisabledBy = null;
      DisabledOn = null;
    }
  }

  public virtual EntityId GetEntityId()
  {
    if (RealmId.HasValue && Realm is null)
    {
      throw new InvalidOperationException("The realm is required.");
    }
    return new EntityId(EntityType, Id, Realm?.Id);
  }

  public void RemoveIdentifier(string key, DateTime? removedOn = null, ActingParty? party = null)
  {
    key = key.Trim();
    UserIdentifier? identifier = CustomIdentifiers.SingleOrDefault(identifier => identifier.Key == key);
    if (identifier is not null)
    {
      UserIdentifierChanged @event = new(key, new Change<string>(identifier.Value, New: null));
      Record(@event, removedOn, party);

      CustomIdentifiers.Remove(identifier);
    }
  }

  public void SetIdentifier(string key, string value, DateTime? changedOn = null, ActingParty? party = null)
  {
    key = key.Trim();
    value = value.Trim();
    UserIdentifier? identifier = CustomIdentifiers.SingleOrDefault(identifier => identifier.Key == key);
    if (identifier is null || identifier.Value != value)
    {
      UserIdentifierChanged @event = new(key, new Change<string>(identifier?.Value, value));
      Record(@event, changedOn, party);

      if (identifier is null)
      {
        identifier = new UserIdentifier(this, key, value);
        CustomIdentifiers.Add(identifier);
      }
      else
      {
        identifier.Update(value);
      }
    }
  }

  public virtual void SetUniqueName(string uniqueName, DateTime? changedOn = null, ActingParty? party = null)
  {
    uniqueName = uniqueName.Trim();
    if (UniqueName != uniqueName)
    {
      UserUniqueNameChanged @event = new(new Change<string>(UniqueName, uniqueName));
      UniqueName = uniqueName;
      UniqueNameNormalized = UniqueName.ToUpperInvariant();

      Record(@event, changedOn, party);
    }
  }

  public virtual void Unassign(Role role, DateTime? unassignedOn = null, ActingParty? party = null)
  {
    if (Roles.Remove(role))
    {
      Record(new UserRoleUnassigned(role.Id), unassignedOn, party);
    }
  }

  public virtual void Update(
    Optional<string>? firstName,
    Optional<string>? middleName,
    Optional<string>? lastName,
    Optional<string>? nickname,
    Optional<DateTime?>? birthdate,
    Optional<string>? gender,
    Optional<string>? locale,
    Optional<string>? timeZone,
    Optional<string>? picture,
    Optional<string>? profile,
    Optional<string>? website,
    IEnumerable<CustomAttributeDto>? customAttributes,
    DateTime? updatedOn = null,
    ActingParty? party = null)
  {
    UserUpdated @event = new();

    if (firstName is not null)
    {
      string? firstNameValue = firstName.Value?.CleanTrim();
      if (FirstName != firstNameValue)
      {
        @event.FirstName = new Change<string>(FirstName, firstNameValue);
        FirstName = firstNameValue;
      }
    }

    if (middleName is not null)
    {
      string? middleNameValue = middleName.Value?.CleanTrim();
      if (MiddleName != middleNameValue)
      {
        @event.MiddleName = new Change<string>(MiddleName, middleNameValue);
        MiddleName = middleNameValue;
      }
    }

    if (lastName is not null)
    {
      string? lastNameValue = lastName.Value?.CleanTrim();
      if (LastName != lastNameValue)
      {
        @event.LastName = new Change<string>(LastName, lastNameValue);
        LastName = lastNameValue;
      }
    }

    if (nickname is not null)
    {
      string? nicknameValue = nickname.Value?.CleanTrim();
      if (Nickname != nicknameValue)
      {
        @event.Nickname = new Change<string>(Nickname, nicknameValue);
        Nickname = nicknameValue;
      }
    }

    if (birthdate is not null && Birthdate != birthdate.Value)
    {
      @event.Birthdate = new Change<DateTime?>(Birthdate, birthdate.Value);
      Birthdate = birthdate.Value;
    }

    if (gender is not null)
    {
      string? genderValue = gender.Value?.CleanTrim();
      if (Gender != genderValue)
      {
        @event.Gender = new Change<string>(Gender, genderValue);
        Gender = genderValue;
      }
    }

    if (locale is not null)
    {
      string? localeValue = locale.Value?.CleanTrim();
      if (Locale != localeValue)
      {
        @event.Locale = new Change<string>(Locale, localeValue);
        Locale = localeValue;
      }
    }

    if (timeZone is not null)
    {
      string? timeZoneValue = timeZone.Value?.CleanTrim();
      if (TimeZone != timeZoneValue)
      {
        @event.TimeZone = new Change<string>(TimeZone, timeZoneValue);
        TimeZone = timeZoneValue;
      }
    }

    if (picture is not null)
    {
      string? pictureValue = picture.Value?.CleanTrim();
      if (Picture != pictureValue)
      {
        @event.Picture = new Change<string>(Picture, pictureValue);
        Picture = pictureValue;
      }
    }

    if (profile is not null)
    {
      string? profileValue = profile.Value?.CleanTrim();
      if (Profile != profileValue)
      {
        @event.Profile = new Change<string>(Profile, profileValue);
        Profile = profileValue;
      }
    }

    if (website is not null)
    {
      string? websiteValue = website.Value?.CleanTrim();
      if (Website != websiteValue)
      {
        @event.Website = new Change<string>(Website, websiteValue);
        Website = websiteValue;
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

    if (@event.HasChanges())
    {
      Record(@event, updatedOn, party);
    }
  }

  public override string ToString() => $"{FullName ?? UniqueName} | {base.ToString()}";
}
