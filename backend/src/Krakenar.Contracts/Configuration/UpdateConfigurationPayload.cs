using Krakenar.Contracts.Settings;

namespace Krakenar.Contracts.Configuration;

public record UpdateConfigurationPayload
{
  public UniqueNameSettingsDto? UniqueNameSettings { get; set; }
  public PasswordSettingsDto? PasswordSettings { get; set; }
}
