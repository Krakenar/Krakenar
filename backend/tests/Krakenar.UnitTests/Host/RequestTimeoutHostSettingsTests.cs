using System.Text.Json;

namespace Krakenar.Host;

[Trait(Traits.Category, Categories.Unit)]
public class RequestTimeoutHostSettingsTests
{
  [Fact(DisplayName = "appsettings.json: it should set a finite inbound request timeout.")]
  public void Given_DefaultAppSettings_When_Read_Then_RequestTimeoutIsFinite()
  {
    using JsonDocument document = ReadHostSettings("appsettings.json");

    int timeoutSeconds = document.RootElement.GetProperty("RequestTimeouts").GetProperty("TimeoutSeconds").GetInt32();
    Assert.InRange(timeoutSeconds, 1, 120);
    Assert.Equal(30, timeoutSeconds);
  }

  [Fact(DisplayName = "Startup: it should enable request timeouts and exclude health probes.")]
  public void Given_HostStartup_When_Inspected_Then_RequestTimeoutsAreConfigured()
  {
    string startup = File.ReadAllText(Path.Combine(GetHostSourceDirectory(), "Startup.cs"));

    Assert.Contains("UseKrakenarRequestTimeouts()", startup, StringComparison.Ordinal);
    Assert.Contains("DisableRequestTimeout()", startup, StringComparison.Ordinal);
  }

  private static JsonDocument ReadHostSettings(string fileName)
  {
    string path = Path.Combine(GetHostSourceDirectory(), fileName);
    Assert.True(File.Exists(path), $"The host settings file was not found at '{path}'.");
    return JsonDocument.Parse(File.ReadAllText(path));
  }

  private static string GetHostSourceDirectory()
  {
    DirectoryInfo? directory = new(AppContext.BaseDirectory);
    while (directory is not null)
    {
      string candidate = Path.Combine(directory.FullName, "backend", "src", "Krakenar.Host");
      if (Directory.Exists(candidate))
      {
        return candidate;
      }

      directory = directory.Parent;
    }

    throw new InvalidOperationException("The Krakenar.Host source directory was not found.");
  }
}
