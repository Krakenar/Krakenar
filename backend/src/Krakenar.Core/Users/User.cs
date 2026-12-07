using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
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

  // TODO(fpion): password fields

  public bool IsDisabled { get; private set; }
  public string? DisabledBy { get; private set; }
  public DateTime? DisabledOn { get; private set; }

  public AddressPayload? Address { get; private set; } // TODO(fpion): columns
  public EmailPayload? Email { get; private set; } // TODO(fpion): columns + Normalized
  public PhonePayload? Phone { get; private set; } // TODO(fpion): columns
  public bool IsConfirmed { get; private set; } // TODO(fpion): IsConfirmed?

  public string? FirstName { get; private set; }
  public string? MiddleName { get; private set; }
  public string? LastName { get; private set; }
  public string? FullName { get; private set; } // TODO(fpion): FullName?
  public string? Nickname { get; private set; }

  public DateTime? Birthdate { get; private set; }
  public string? Gender { get; private set; }
  public string? Locale { get; private set; }
  public string? TimeZone { get; private set; }

  public string? Picture { get; private set; }
  public string? Profile { get; private set; }
  public string? Website { get; private set; }

  // TODO(fpion): AuthenticatedOn

  public string? CustomAttributes { get; private set; }
  // TODO(fpion): CustomIdentifiers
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
    Optional<AddressPayload>? address, // TODO(fpion): separate event?
    Optional<EmailPayload>? email, // TODO(fpion): separate event?
    Optional<PhonePayload>? phone, // TODO(fpion): separate event?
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

    ApplyContact(address, Address, CopyAddress, change => @event.Address = change, value => Address = value);
    ApplyContact(email, Email, CopyEmail, change => @event.Email = change, value => Email = value);
    ApplyContact(phone, Phone, CopyPhone, change => @event.Phone = change, value => Phone = value);

    Apply(firstName, FirstName, change => @event.FirstName = change, value => FirstName = value);
    Apply(middleName, MiddleName, change => @event.MiddleName = change, value => MiddleName = value);
    Apply(lastName, LastName, change => @event.LastName = change, value => LastName = value);
    Apply(nickname, Nickname, change => @event.Nickname = change, value => Nickname = value);

    if (birthdate is not null && Birthdate != birthdate.Value)
    {
      @event.Birthdate = new Change<DateTime?>(Birthdate, birthdate.Value);
      Birthdate = birthdate.Value;
    }

    Apply(gender, Gender, change => @event.Gender = change, value => Gender = value);
    Apply(locale, Locale, change => @event.Locale = change, value => Locale = value);
    Apply(timeZone, TimeZone, change => @event.TimeZone = change, value => TimeZone = value);

    Apply(picture, Picture, change => @event.Picture = change, value => Picture = value);
    Apply(profile, Profile, change => @event.Profile = change, value => Profile = value);
    Apply(website, Website, change => @event.Website = change, value => Website = value);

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

  #region TODO(fpion): refactor
  private static void Apply(Optional<string>? optional, string? current, Action<Change<string>> changed, Action<string?> assign)
  {
    if (optional is null)
    {
      return;
    }

    string? value = optional.Value?.CleanTrim();
    if (current != value)
    {
      changed(new Change<string>(current, value));
      assign(value);
    }
  }

  private static void ApplyContact<T>(Optional<T>? optional, T? current, Func<T?, T?> copy, Action<Change<T>> changed, Action<T?> assign) where T : class
  {
    if (optional is null)
    {
      return;
    }

    T? value = copy(optional.Value);
    if (!EqualityComparer<T>.Default.Equals(current, value))
    {
      changed(new Change<T>(current, value));
      assign(value);
    }
  }

  private static AddressPayload? CopyAddress(AddressPayload? address)
  {
    return address is null
      ? null
      : new AddressPayload(address.Street.Trim(), address.Locality.Trim(), address.Country.Trim(), address.PostalCode?.CleanTrim(), address.Region?.CleanTrim(), address.IsVerified);
  }

  private static EmailPayload? CopyEmail(EmailPayload? email)
  {
    return email is null ? null : new EmailPayload(email.Address.Trim(), email.IsVerified);
  }

  private static PhonePayload? CopyPhone(PhonePayload? phone)
  {
    return phone is null ? null : new PhonePayload(phone.Number.Trim(), phone.CountryCode?.CleanTrim(), phone.Extension?.CleanTrim(), phone.IsVerified);
  }
  #endregion
}
