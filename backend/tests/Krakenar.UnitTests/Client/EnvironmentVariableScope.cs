namespace Krakenar.Client;

internal sealed class EnvironmentVariableScope : IDisposable
{
  public static readonly string[] Names =
  [
    "KRAKENAR_BASE_URL",
    "KRAKENAR_API_KEY",
    "KRAKENAR_BASIC_USERNAME",
    "KRAKENAR_BASIC_PASSWORD",
    "KRAKENAR_BEARER_TOKEN",
    "KRAKENAR_REALM",
    "KRAKENAR_SUBJECT"
  ];

  private readonly Dictionary<string, string?> _original = [];

  public EnvironmentVariableScope()
  {
    foreach (string name in Names)
    {
      _original[name] = Environment.GetEnvironmentVariable(name);
      Environment.SetEnvironmentVariable(name, null);
    }
  }

  public static void Set(string name, string? value) => Environment.SetEnvironmentVariable(name, value);

  public void Dispose()
  {
    foreach (KeyValuePair<string, string?> pair in _original)
    {
      Environment.SetEnvironmentVariable(pair.Key, pair.Value);
    }
    GC.SuppressFinalize(this);
  }
}
