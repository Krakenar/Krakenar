using System.Text.Json;

namespace Krakenar.Host;

[Trait(Traits.Category, Categories.Unit)]
public class DatabaseMigrateSettingsTests
{
  [Fact(DisplayName = "appsettings.json: it should disable startup migration by default.")]
  public void Given_DefaultAppSettings_When_Read_Then_MigrateIsFalse()
  {
    using JsonDocument document = ReadHostSettings("appsettings.json");

    Assert.False(document.RootElement.GetProperty("Database").GetProperty("Migrate").GetBoolean());
  }

  [Fact(DisplayName = "appsettings.Development.json: it should enable startup migration.")]
  public void Given_DevelopmentAppSettings_When_Read_Then_MigrateIsTrue()
  {
    using JsonDocument document = ReadHostSettings("appsettings.Development.json");

    Assert.True(document.RootElement.GetProperty("Database").GetProperty("Migrate").GetBoolean());
  }

  [Fact(DisplayName = "Program: it should pass DatabaseSettings.Migrate to MigrateDatabaseCommand.")]
  public void Given_HostProgram_When_Inspected_Then_MigrateFlagIsForwarded()
  {
    string source = File.ReadAllText(Path.Combine(GetHostSourceDirectory(), "Program.cs"));

    Assert.Contains("new(database.Migrate)", source, StringComparison.Ordinal);
    Assert.Contains("MigrateDatabaseCommand", source, StringComparison.Ordinal);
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
