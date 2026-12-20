using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Sessions;

namespace Krakenar.Contracts.Users;

public class UserDto : IAggregateDto
{
  public Guid Id { get; set; }
  public long Version { get; set; }

  public RealmDto? Realm { get; set; }

  public string UniqueName { get; set; } = string.Empty;

  public bool HasPassword { get; set; }
  public ActorDto? PasswordChangedBy { get; set; }
  public DateTime? PasswordChangedOn { get; set; }

  public bool IsDisabled { get; set; }
  public ActorDto? DisabledBy { get; set; }
  public DateTime? DisabledOn { get; set; }

  public AddressDto? Address { get; set; }
  public EmailDto? Email { get; set; }
  public PhoneDto? Phone { get; set; }
  public bool IsConfirmed { get; set; }

  public string? FirstName { get; set; }
  public string? MiddleName { get; set; }
  public string? LastName { get; set; }
  public string? FullName { get; set; }
  public string? Nickname { get; set; }

  public DateTime? Birthdate { get; set; }
  public string? Gender { get; set; }
  public LocaleDto? Locale { get; set; }
  public string? TimeZone { get; set; }

  public string? Picture { get; set; }
  public string? Profile { get; set; }
  public string? Website { get; set; }

  public DateTime? AuthenticatedOn { get; set; }

  public Dictionary<string, string> CustomAttributes { get; set; } = [];
  public Dictionary<string, string> CustomIdentifiers { get; set; } = [];
  public List<RoleDto> Roles { get; set; } = [];
  public List<SessionDto> Sessions { get; set; } = [];

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }

  public override bool Equals(object? obj) => obj is UserDto user && user.Realm?.Id == Realm?.Id && user.Id == Id;
  public override int GetHashCode() => HashCode.Combine(Realm?.Id, Id);
  public override string ToString() => $"{FullName ?? UniqueName} | {base.ToString()} (Id={Id})";
}
