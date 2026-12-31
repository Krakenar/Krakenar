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

  [Fact(DisplayName = "Program: it should execute MigrateDatabaseCommand, which reads DatabaseSettings.Migrate.")]
  public void Given_HostProgram_When_Inspected_Then_MigrateCommandIsExecuted()
  {
    string program = File.ReadAllText(Path.Combine(GetHostSourceDirectory(), "Program.cs"));
    string handler = File.ReadAllText(Path.Combine(GetEntityFrameworkCoreSourceDirectory(), "MigrateDatabase.cs"));

    Assert.Contains("MigrateDatabaseCommand", program, StringComparison.Ordinal);
    Assert.Contains("Settings.Migrate", handler, StringComparison.Ordinal);
  }

  private static JsonDocument ReadHostSettings(string fileName)
  {
    string path = Path.Combine(GetHostSourceDirectory(), fileName);
    Assert.True(File.Exists(path), $"The host settings file was not found at '{path}'.");
    return JsonDocument.Parse(File.ReadAllText(path));
  }

  private static string GetHostSourceDirectory() => GetSourceDirectory("Krakenar.Host");

  private static string GetEntityFrameworkCoreSourceDirectory() => GetSourceDirectory("Krakenar.EntityFrameworkCore");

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
