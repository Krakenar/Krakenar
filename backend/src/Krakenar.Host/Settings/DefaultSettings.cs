using Logitar;

namespace Krakenar.Host.Settings;

internal sealed class DefaultSettings
{
  private const string SectionKey = "Defaults";

  public string DefaultLocale { get; set; } = string.Empty;
  public string? Username { get; set; }
  public string? Password { get; set; }

  public static DefaultSettings Initialize(IConfiguration? configuration)
  {
    DefaultSettings settings = new();
    configuration?.GetSection(SectionKey).Bind(settings);

    settings.DefaultLocale = EnvironmentHelper.GetString("DEFAULT_LOCALE", settings.DefaultLocale);

    string? username = EnvironmentHelper.TryGetString("DEFAULT_USERNAME");
    if (!string.IsNullOrWhiteSpace(username))
    {
      settings.Username = username;
    }

    string? password = EnvironmentHelper.TryGetString("DEFAULT_PASSWORD");
    if (!string.IsNullOrWhiteSpace(password))
    {
      settings.Password = password;
    }

    return settings;
  }
}
