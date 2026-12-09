using Krakenar.Contracts.Settings;

namespace Krakenar.Contracts.Configuration;

public record ReplaceConfigurationPayload
{
  public UniqueNameSettingsDto UniqueNameSettings { get; set; } = new();
  public PasswordSettingsDto PasswordSettings { get; set; } = new();
}
