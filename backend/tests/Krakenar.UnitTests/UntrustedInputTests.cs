namespace Krakenar;

[Trait(Traits.Category, Categories.Unit)]
public class UntrustedInputTests
{
  [Fact(DisplayName = "Production source should not execute raw SQL.")]
  public void Given_BackendSource_When_Inspected_Then_RawSqlApisAbsent()
  {
    string[] forbidden =
    [
      "FromSql",
      "ExecuteSqlRaw",
      "ExecuteSqlInterpolated",
      "SqlQueryRaw",
      "SqlQuery<"
    ];

    List<string> matches = [];
    foreach (string path in EnumerateSourceFiles())
    {
      string source = File.ReadAllText(path);
      foreach (string token in forbidden)
      {
        if (source.Contains(token, StringComparison.Ordinal))
        {
          matches.Add($"{Path.GetRelativePath(GetBackendSourceDirectory(), path)}: {token}");
        }
      }
    }

    Assert.True(matches.Count == 0, $"Raw SQL APIs must stay out of production source: {string.Join(", ", matches)}.");
  }

  [Fact(DisplayName = "Production source should not accept file uploads.")]
  public void Given_BackendSource_When_Inspected_Then_UploadApisAbsent()
  {
    string[] forbidden = ["IFormFile", "multipart/form-data"];

    List<string> matches = [];
    foreach (string path in EnumerateSourceFiles())
    {
      string source = File.ReadAllText(path);
      foreach (string token in forbidden)
      {
        if (source.Contains(token, StringComparison.OrdinalIgnoreCase))
        {
          matches.Add($"{Path.GetRelativePath(GetBackendSourceDirectory(), path)}: {token}");
        }
      }
    }

    Assert.True(matches.Count == 0, $"File-upload APIs must stay out of production source: {string.Join(", ", matches)}.");
  }

  [Fact(DisplayName = "Production JSON serialization should not enable type-name handling.")]
  public void Given_BackendSource_When_Inspected_Then_TypeNameHandlingAbsent()
  {
    List<string> matches = [];
    foreach (string path in EnumerateSourceFiles())
    {
      if (File.ReadAllText(path).Contains("TypeNameHandling", StringComparison.Ordinal))
      {
        matches.Add(Path.GetRelativePath(GetBackendSourceDirectory(), path));
      }
    }

    Assert.True(matches.Count == 0, $"JSON type-name handling must stay disabled: {string.Join(", ", matches)}.");
  }

  [Fact(DisplayName = "Queriers should escape LIKE patterns.")]
  public void Given_Queriers_When_Inspected_Then_LikeCallsUseEscapeCharacter()
  {
    string queriers = Path.Combine(GetBackendSourceDirectory(), "Krakenar.EntityFrameworkCore", "Queriers");
    Assert.True(Directory.Exists(queriers));

    List<string> unescaped = [];
    foreach (string path in Directory.GetFiles(queriers, "*Querier.cs"))
    {
      foreach (string line in File.ReadAllLines(path))
      {
        if (line.Contains("EF.Functions.Like(", StringComparison.Ordinal) && !line.Contains(@"@""\""", StringComparison.Ordinal))
        {
          unescaped.Add($"{Path.GetFileName(path)}: {line.Trim()}");
        }
      }
    }

    Assert.True(unescaped.Count == 0, $"LIKE queries must pass the escape character: {string.Join("; ", unescaped)}.");
  }

  private static IEnumerable<string> EnumerateSourceFiles()
  {
    return Directory.GetFiles(GetBackendSourceDirectory(), "*.cs", SearchOption.AllDirectories)
      .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
        && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase));
  }

  private static string GetBackendSourceDirectory()
  {
    DirectoryInfo? directory = new(AppContext.BaseDirectory);
    while (directory is not null)
    {
      string candidate = Path.Combine(directory.FullName, "backend", "src");
      if (Directory.Exists(candidate))
      {
        return candidate;
      }
      directory = directory.Parent;
    }

    throw new InvalidOperationException("The backend source directory was not found.");
  }
}
