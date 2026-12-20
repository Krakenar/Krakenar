using Krakenar.Contracts.Contacts;

namespace Krakenar.Contracts.Users;

public record CreateOrReplaceUserPayload
{
  public string UniqueName { get; set; } = string.Empty;

  public AddressPayload? Address { get; set; }
  public EmailPayload? Email { get; set; }
  public PhonePayload? Phone { get; set; }

  public string? FirstName { get; set; }
  public string? MiddleName { get; set; }
  public string? LastName { get; set; }
  public string? Nickname { get; set; }

  public DateTime? Birthdate { get; set; }
  public string? Gender { get; set; }
  public string? Locale { get; set; }
  public string? TimeZone { get; set; }

  public string? Picture { get; set; }
  public string? Profile { get; set; }
  public string? Website { get; set; }

  public Dictionary<string, string> CustomAttributes { get; set; } = [];

  public CreateOrReplaceUserPayload()
  {
  }

  public CreateOrReplaceUserPayload(string uniqueName)
  {
    UniqueName = uniqueName;
  }
}
