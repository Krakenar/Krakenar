namespace Krakenar.Core.Contents;

public static class ContentHelper
{
  public static bool IsInvariant(string language) => language.Trim().Equals("invariant", StringComparison.InvariantCultureIgnoreCase);
}
