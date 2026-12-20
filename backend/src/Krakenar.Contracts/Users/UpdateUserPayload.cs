using Krakenar.Contracts.Contacts;

namespace Krakenar.Contracts.Users;

public record UpdateUserPayload
{
  public string? UniqueName { get; set; }

  public Optional<AddressPayload>? Address { get; set; }
  public Optional<EmailPayload>? Email { get; set; }
  public Optional<PhonePayload>? Phone { get; set; }

  public Optional<string>? FirstName { get; set; }
  public Optional<string>? MiddleName { get; set; }
  public Optional<string>? LastName { get; set; }
  public Optional<string>? Nickname { get; set; }

  public Optional<DateTime?>? Birthdate { get; set; }
  public Optional<string>? Gender { get; set; }
  public Optional<string>? Locale { get; set; }
  public Optional<string>? TimeZone { get; set; }

  public Optional<string>? Picture { get; set; }
  public Optional<string>? Profile { get; set; }
  public Optional<string>? Website { get; set; }

  public Dictionary<string, string>? CustomAttributes { get; set; }
}
