using Krakenar.Contracts.Settings;

namespace Krakenar.Contracts.Configuration;

public class ConfigurationDto
{
  public UniqueNameSettingsDto UniqueNameSettings { get; set; } = new();
  public PasswordSettingsDto PasswordSettings { get; set; } = new();
}
