using System.Text.Json;

namespace Krakenar.Host;

[Trait(Traits.Category, Categories.Unit)]
public class RateLimitingHostSettingsTests
{
  [Fact(DisplayName = "appsettings.json: it should configure the four rate-limiting policies.")]
  public void Given_DefaultAppSettings_When_Read_Then_PoliciesAreConfigured()
  {
    using JsonDocument document = ReadHostSettings("appsettings.json");

    JsonElement rateLimiting = document.RootElement.GetProperty("RateLimiting");
    Assert.True(rateLimiting.GetProperty("Enabled").GetBoolean());
    AssertPolicy(rateLimiting.GetProperty("Global"), permitLimit: 100, window: 1);
    AssertPolicy(rateLimiting.GetProperty("Authentication"), permitLimit: 10, window: 60);
    AssertPolicy(rateLimiting.GetProperty("Messaging"), permitLimit: 20, window: 60);
    AssertPolicy(rateLimiting.GetProperty("Password"), permitLimit: 5, window: 60);
  }

  [Fact(DisplayName = "Startup: it should enable rate limiting after identity resolution and exclude health probes.")]
  public void Given_HostStartup_When_Inspected_Then_RateLimitingIsConfigured()
  {
    string startup = File.ReadAllText(Path.Combine(GetHostSourceDirectory(), "Startup.cs"));

    int subjectIndex = startup.IndexOf("ResolveSubject", StringComparison.Ordinal);
    int rateLimitingIndex = startup.IndexOf("UseKrakenarRateLimiting()", StringComparison.Ordinal);
    int authorizationIndex = startup.IndexOf("UseAuthorization()", StringComparison.Ordinal);

    Assert.True(subjectIndex >= 0);
    Assert.True(rateLimitingIndex > subjectIndex);
    Assert.True(authorizationIndex > rateLimitingIndex);
    Assert.Contains("DisableRateLimiting()", startup, StringComparison.Ordinal);
  }

  private static void AssertPolicy(JsonElement policy, int permitLimit, int window)
  {
    Assert.Equal(permitLimit, policy.GetProperty("PermitLimit").GetInt32());
    Assert.Equal(window, policy.GetProperty("Window").GetInt32());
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
