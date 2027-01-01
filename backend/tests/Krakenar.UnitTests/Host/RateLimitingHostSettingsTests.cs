using System.Text.Json;

namespace Krakenar.Host;

[Trait(Traits.Category, Categories.Unit)]
public class RateLimitingHostSettingsTests
{
  [Fact(DisplayName = "appsettings.json: it should set a finite API rate limit.")]
  public void Given_DefaultAppSettings_When_Read_Then_RateLimitIsFinite()
  {
    using JsonDocument document = ReadHostSettings("appsettings.json");

    JsonElement rateLimiting = document.RootElement.GetProperty("RateLimiting");
    int permitLimit = rateLimiting.GetProperty("PermitLimit").GetInt32();
    int windowSeconds = rateLimiting.GetProperty("WindowSeconds").GetInt32();

    Assert.True(rateLimiting.GetProperty("IsEnabled").GetBoolean());
    Assert.True(permitLimit > 0);
    Assert.True(windowSeconds > 0);
    Assert.Equal(300, permitLimit);
    Assert.Equal(60, windowSeconds);
  }

  [Fact(DisplayName = "Startup: it should enable rate limiting and exclude health probes.")]
  public void Given_HostStartup_When_Inspected_Then_RateLimitingIsConfigured()
  {
    string startup = File.ReadAllText(Path.Combine(GetHostSourceDirectory(), "Startup.cs"));

    Assert.Contains("UseKrakenarRateLimiting()", startup, StringComparison.Ordinal);
    Assert.Contains("DisableRateLimiting()", startup, StringComparison.Ordinal);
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
