using Krakenar.Core.Passwords;

namespace Krakenar;

public sealed class FakePassword : Password
{
  private readonly string _encoded;
  private readonly HashSet<string> _matches;

  public FakePassword(string encoded, params string[] matches)
  {
    _encoded = encoded;
    _matches = new HashSet<string>(matches, StringComparer.Ordinal);
  }

  public override string Encode() => _encoded;

  public override bool IsMatch(string password) => _matches.Contains(password);
}
