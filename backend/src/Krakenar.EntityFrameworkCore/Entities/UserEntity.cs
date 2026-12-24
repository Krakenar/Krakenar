using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Contacts;
using Krakenar.Core.Users;
using Krakenar.Core.Users.Events;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.EntityFrameworkCore.Serializers;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class UserEntity : AggregateEntity, IRealmScopedEntity
{
  public int UserId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }
  public Guid Id { get; private set; }

  public string UniqueName { get; private set; } = string.Empty;
  public string UniqueNameNormalized { get; private set; } = string.Empty;

  public bool HasPassword { get; private set; }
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
  public bool IsAddressVerified { get; private set; }
  public string? AddressVerifiedBy { get; private set; }
  public DateTime? AddressVerifiedOn { get; private set; }

  public string? EmailAddress { get; private set; }
  public string? EmailAddressNormalized { get; private set; }
  public bool IsEmailVerified { get; private set; }
  public string? EmailVerifiedBy { get; private set; }
  public DateTime? EmailVerifiedOn { get; private set; }

  public string? PhoneCountryCode { get; private set; }
  public string? PhoneNumber { get; private set; }
  public string? PhoneExtension { get; private set; }
  public string? PhoneE164Formatted { get; private set; }
  public bool IsPhoneVerified { get; private set; }
  public string? PhoneVerifiedBy { get; private set; }
  public DateTime? PhoneVerifiedOn { get; private set; }

  public bool IsConfirmed { get; private set; }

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

  public List<UserIdentifierEntity> Identifiers { get; private set; } = [];
  public List<UserRoleEntity> Roles { get; private set; } = [];

  public UserEntity(UserId userId, int? realmId, UserCreated @event) : base(userId.StreamId, @event)
  {
    RealmId = realmId;
    Id = userId.EntityId;

    UniqueName = @event.UniqueName.Value;
    UniqueNameNormalized = @event.UniqueName.Normalized;

    if (@event.PasswordHash is not null)
    {
      SetPassword(@event.PasswordHash, @event);
    }
  }

  private UserEntity() : base()
  {
  }

  public void Apply(UserAddressChanged @event)
  {
    base.Apply(@event);

    AddressStreet = @event.Address?.Street;
    AddressLocality = @event.Address?.Locality;
    AddressPostalCode = @event.Address?.PostalCode;
    AddressRegion = @event.Address?.Region;
    AddressCountry = @event.Address?.Country;
    AddressFormatted = @event.Address?.ToString();

    if (!IsAddressVerified && @event.Address?.IsVerified == true)
    {
      IsAddressVerified = true;
      AddressVerifiedBy = @event.GetActorId();
      AddressVerifiedOn = @event.OccurredOn.AsUniversalTime();
    }
    else if (IsAddressVerified && @event.Address?.IsVerified != true)
    {
      IsAddressVerified = false;
      AddressVerifiedBy = null;
      AddressVerifiedOn = null;
    }

    SetConfirmed();
  }

  public void Apply(UserDisabled @event)
  {
    base.Apply(@event);

    IsDisabled = true;
    DisabledBy = @event.GetActorId();
    DisabledOn = @event.OccurredOn.AsUniversalTime();
  }

  public void Apply(UserEmailChanged @event)
  {
    base.Apply(@event);

    EmailAddress = @event.Email?.Address;
    EmailAddressNormalized = @event.Email?.Normalized;

    if (!IsEmailVerified && @event.Email?.IsVerified == true)
    {
      IsEmailVerified = true;
      EmailVerifiedBy = @event.GetActorId();
      EmailVerifiedOn = @event.OccurredOn.AsUniversalTime();
    }
    else if (IsEmailVerified && @event.Email?.IsVerified != true)
    {
      IsEmailVerified = false;
      EmailVerifiedBy = null;
      EmailVerifiedOn = null;
    }

    SetConfirmed();
  }

  public void Apply(UserEnabled @event)
  {
    base.Apply(@event);

    IsDisabled = false;
    DisabledBy = null;
    DisabledOn = null;
  }

  public void Apply(UserIdentifierChanged @event)
  {
    base.Apply(@event);

    UserIdentifierEntity? identifier = Identifiers.SingleOrDefault(x => x.Key == @event.Key.Value);
    if (identifier is null)
    {
      Identifiers.Add(new UserIdentifierEntity(this, @event));
    }
    else
    {
      identifier.Apply(@event);
    }
  }

  public void Apply(UserIdentifierRemoved @event)
  {
    base.Apply(@event);

    UserIdentifierEntity? identifier = Identifiers.SingleOrDefault(x => x.Key == @event.Key.Value);
    if (identifier is not null)
    {
      Identifiers.Remove(identifier);
    }
  }

  public void Apply(UserPasswordChanged @event) => SetPassword(@event.PasswordHash, @event);
  public void Apply(UserPasswordRemoved @event)
  {
    base.Apply(@event);

    HasPassword = false;
    PasswordHash = null;
    PasswordChangedBy = null;
    PasswordChangedOn = null;
  }
  public void Apply(UserPasswordReset @event) => SetPassword(@event.PasswordHash, @event);
  public void Apply(UserPasswordSet @event) => SetPassword(@event.PasswordHash, @event);

  public void Apply(UserPhoneChanged @event)
  {
    base.Apply(@event);

    PhoneCountryCode = @event.Phone?.CountryCode;
    PhoneNumber = @event.Phone?.Number;
    PhoneExtension = @event.Phone?.Extension;
    PhoneE164Formatted = @event.Phone?.FormatToE164();

    if (!IsPhoneVerified && @event.Phone?.IsVerified == true)
    {
      IsPhoneVerified = true;
      PhoneVerifiedBy = @event.GetActorId();
      PhoneVerifiedOn = @event.OccurredOn.AsUniversalTime();
    }
    else if (IsPhoneVerified && @event.Phone?.IsVerified != true)
    {
      IsPhoneVerified = false;
      PhoneVerifiedBy = null;
      PhoneVerifiedOn = null;
    }

    SetConfirmed();
  }

  public void Apply(RoleEntity role, UserRoleAssigned @event)
  {
    Apply(@event);

    if (!Roles.Any(r => r.RoleId == role.RoleId))
    {
      Roles.Add(new UserRoleEntity(this, role));
    }
  }

  public void Apply(UserRoleUnassigned @event)
  {
    base.Apply(@event);

    UserRoleEntity? entity = Roles.SingleOrDefault(r => r.Role?.StreamId == @event.RoleId.Value);
    if (entity is not null)
    {
      Roles.Remove(entity);
    }
  }

  public void Apply(UserUniqueNameChanged @event)
  {
    base.Apply(@event);

    UniqueName = @event.UniqueName.Value;
    UniqueNameNormalized = @event.UniqueName.Normalized;
  }

  public void Apply(UserUpdated @event)
  {
    base.Apply(@event);

    if (@event.FirstName is not null)
    {
      FirstName = @event.FirstName.Value?.Value;
    }
    if (@event.MiddleName is not null)
    {
      MiddleName = @event.MiddleName.Value?.Value;
    }
    if (@event.LastName is not null)
    {
      LastName = @event.LastName.Value?.Value;
    }
    FullName = PersonName.BuildFullName(FirstName, MiddleName, LastName);
    if (@event.Nickname is not null)
    {
      Nickname = @event.Nickname.Value?.Value;
    }

    if (@event.Birthdate is not null)
    {
      Birthdate = @event.Birthdate.Value?.Value.AsUniversalTime();
    }
    if (@event.Gender is not null)
    {
      Gender = @event.Gender.Value?.Value;
    }
    if (@event.Locale is not null)
    {
      Locale = @event.Locale.Value?.Code;
    }
    if (@event.TimeZone is not null)
    {
      TimeZone = @event.TimeZone.Value?.Id;
    }

    if (@event.Picture is not null)
    {
      Picture = @event.Picture.Value?.Value;
    }
    if (@event.Profile is not null)
    {
      Profile = @event.Profile.Value?.Value;
    }
    if (@event.Website is not null)
    {
      Website = @event.Website.Value?.Value;
    }

    if (@event.CustomAttributes is not null)
    {
      CustomAttributes = CustomAttributesSerializer.Serialize(@event.CustomAttributes);
    }
  }

  public void Authenticate(DateTime authenticatedOn)
  {
    authenticatedOn = authenticatedOn.AsUniversalTime();
    if (AuthenticatedOn is null || AuthenticatedOn < authenticatedOn)
    {
      AuthenticatedOn = authenticatedOn;
    }
  }

  public override IReadOnlyCollection<ActorId> GetActorIds()
  {
    HashSet<ActorId> actorIds = new(base.GetActorIds());
    if (Realm is not null)
    {
      actorIds.AddRange(Realm.GetActorIds());
    }
    if (PasswordChangedBy is not null)
    {
      actorIds.Add(new ActorId(PasswordChangedBy));
    }
    if (DisabledBy is not null)
    {
      actorIds.Add(new ActorId(DisabledBy));
    }
    if (AddressVerifiedBy is not null)
    {
      actorIds.Add(new ActorId(AddressVerifiedBy));
    }
    if (EmailVerifiedBy is not null)
    {
      actorIds.Add(new ActorId(EmailVerifiedBy));
    }
    if (PhoneVerifiedBy is not null)
    {
      actorIds.Add(new ActorId(PhoneVerifiedBy));
    }
    foreach (UserRoleEntity entity in Roles)
    {
      if (entity.Role is not null)
      {
        actorIds.AddRange(entity.Role.GetActorIds());
      }
    }
    return actorIds;
  }

  private void SetPassword(string passwordHash, DomainEvent @event)
  {
    Apply(@event);

    HasPassword = true;
    PasswordHash = passwordHash;
    PasswordChangedBy = @event.GetActorId();
    PasswordChangedOn = @event.OccurredOn.AsUniversalTime();
  }

  private void SetConfirmed()
  {
    IsConfirmed = IsAddressVerified || IsEmailVerified || IsPhoneVerified;
  }

  public override string ToString() => $"{FullName ?? UniqueName} | {base.ToString()}";
}
