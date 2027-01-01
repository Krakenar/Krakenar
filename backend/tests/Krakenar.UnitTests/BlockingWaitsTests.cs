using System.Text.RegularExpressions;

namespace Krakenar;

[Trait(Traits.Category, Categories.Unit)]
public partial class BlockingWaitsTests
{
  [GeneratedRegex(@"\.Wait\s*\(", RegexOptions.CultureInvariant)]
  private static partial Regex WaitCallRegex();

  [GeneratedRegex(@"\.GetAwaiter\s*\(\s*\)\s*\.\s*GetResult\s*\(", RegexOptions.CultureInvariant)]
  private static partial Regex GetResultCallRegex();

  [GeneratedRegex(@"\.Result\b", RegexOptions.CultureInvariant)]
  private static partial Regex ResultPropertyRegex();

  [Fact(DisplayName = "Production source should not block on .Result, .Wait(), or GetAwaiter().GetResult().")]
  public void Given_BackendSource_When_Inspected_Then_BlockingWaitsAreAbsent()
  {
    List<string> matches = [];
    foreach (string path in EnumerateSourceFiles())
    {
      string[] lines = File.ReadAllLines(path);
      for (int index = 0; index < lines.Length; index++)
      {
        string line = StripComment(lines[index]);
        if (WaitCallRegex().IsMatch(line) || GetResultCallRegex().IsMatch(line) || ResultPropertyRegex().IsMatch(line))
        {
          matches.Add($"{Path.GetRelativePath(GetBackendSourceDirectory(), path)}:{index + 1}: {lines[index].Trim()}");
        }
      }
    }

    Assert.True(matches.Count == 0, "Blocking waits were found in backend/src:" + Environment.NewLine + string.Join(Environment.NewLine, matches));
  }

  [Fact(DisplayName = "Production source inspection should find C# files under backend/src.")]
  public void Given_BackendSource_When_Enumerated_Then_SourceFilesAreFound()
  {
    Assert.NotEmpty(EnumerateSourceFiles());
  }

  private static string StripComment(string line)
  {
    int comment = line.IndexOf("//", StringComparison.Ordinal);
    return comment < 0 ? line : line[..comment];
  }

  private static string[] EnumerateSourceFiles()
  {
    return Directory.GetFiles(GetBackendSourceDirectory(), "*.cs", SearchOption.AllDirectories)
      .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
        && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
      .ToArray();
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
