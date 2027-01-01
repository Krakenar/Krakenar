using System.Text.Json;

namespace Krakenar.Host;

[Trait(Traits.Category, Categories.Unit)]
public class RequestLimitHostSettingsTests
{
  [Fact(DisplayName = "appsettings.json: it should set a finite request body size.")]
  public void Given_DefaultAppSettings_When_Read_Then_BodySizeIsFinite()
  {
    using JsonDocument document = ReadHostSettings("appsettings.json");

    int bodySize = document.RootElement.GetProperty("RequestLimits").GetProperty("BodySize").GetInt32();
    Assert.InRange(bodySize, 1024, 1024 * 1024 * 1024);
    Assert.Equal(2097152, bodySize);
  }

  [Fact(DisplayName = "AddKrakenarWeb: it should configure request body size limits.")]
  public void Given_WebRegistration_When_Inspected_Then_RequestLimitsAreConfigured()
  {
    string registration = File.ReadAllText(Path.Combine(GetWebSourceDirectory(), "DependencyInjectionExtensions.cs"));

    Assert.Contains("AddKrakenarRequestLimits", registration, StringComparison.Ordinal);
    Assert.Contains("BodySize", File.ReadAllText(Path.Combine(GetWebSourceDirectory(), "Settings", "RequestLimitSettings.cs")), StringComparison.Ordinal);
  }

  private static JsonDocument ReadHostSettings(string fileName)
  {
    string path = Path.Combine(GetHostSourceDirectory(), fileName);
    Assert.True(File.Exists(path), $"The host settings file was not found at '{path}'.");
    return JsonDocument.Parse(File.ReadAllText(path));
  }

  private static string GetHostSourceDirectory() => GetSourceDirectory("Krakenar.Host");

  private static string GetWebSourceDirectory() => GetSourceDirectory("Krakenar.Web");

  private static string GetSourceDirectory(string projectName)
  {
    DirectoryInfo? directory = new(AppContext.BaseDirectory);
    while (directory is not null)
    {
      string candidate = Path.Combine(directory.FullName, "backend", "src", projectName);
      if (Directory.Exists(candidate))
      {
        return candidate;
      }

      directory = directory.Parent;
    }

    throw new InvalidOperationException($"The {projectName} source directory was not found.");
  }
}
