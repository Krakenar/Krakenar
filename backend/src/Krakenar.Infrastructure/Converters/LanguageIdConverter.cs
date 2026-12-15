using Krakenar.Core.Localization;

namespace Krakenar.Infrastructure.Converters;

public sealed class LanguageIdConverter : JsonConverter<LanguageId>
{
  public override LanguageId? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    string? value = reader.GetString();
    return string.IsNullOrWhiteSpace(value) ? null : new LanguageId(value);
  }

  public override void Write(Utf8JsonWriter writer, LanguageId languageId, JsonSerializerOptions options)
  {
    writer.WriteStringValue(languageId.Value);
  }
}
