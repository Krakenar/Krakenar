using Krakenar.Contracts.Settings;

namespace Krakenar.Contracts.Realms;

public record CreateOrReplaceRealmPayload
{
  public string UniqueSlug { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }
  public string? Url { get; set; }

  public UniqueNameSettingsDto UniqueNameSettings { get; set; } = new();
  public PasswordSettingsDto PasswordSettings { get; set; } = new();
  public bool RequireUniqueEmail { get; set; }
  public bool RequireConfirmedAccount { get; set; }

  public Dictionary<string, string> CustomAttributes { get; set; } = [];

  public CreateOrReplaceRealmPayload()
  {
  }

  public CreateOrReplaceRealmPayload(string uniqueSlug)
  {
    UniqueSlug = uniqueSlug;
  }
}
