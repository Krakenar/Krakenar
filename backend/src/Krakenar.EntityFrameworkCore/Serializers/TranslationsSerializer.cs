namespace Krakenar.EntityFrameworkCore.Serializers;

internal static class TranslationsSerializer
{
  public static Dictionary<string, string> Deserialize(string? value)
  {
    return (value is null ? null : JsonSerializer.Deserialize<Dictionary<string, string>>(value)) ?? [];
  }

  public static string? Serialize(IDictionary<string, string> translations)
  {
    return translations.Count < 1 ? null : JsonSerializer.Serialize(translations);
  }
}
