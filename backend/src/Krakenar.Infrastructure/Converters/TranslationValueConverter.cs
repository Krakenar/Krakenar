using Krakenar.Core.Localization;

namespace Krakenar.Infrastructure.Converters;

public sealed class TranslationValueConverter : JsonConverter<TranslationValue>
{
  public override TranslationValue? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    return TranslationValue.TryCreate(reader.GetString());
  }

  public override void Write(Utf8JsonWriter writer, TranslationValue translationValue, JsonSerializerOptions options)
  {
    writer.WriteStringValue(translationValue.Value);
  }
}
