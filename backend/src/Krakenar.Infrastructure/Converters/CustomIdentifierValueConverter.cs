using Krakenar.Core;

namespace Krakenar.Infrastructure.Converters;

public sealed class CustomIdentifierValueConverter : JsonConverter<CustomIdentifierValue>
{
  public override CustomIdentifierValue? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    return CustomIdentifierValue.TryCreate(reader.GetString());
  }

  public override void Write(Utf8JsonWriter writer, CustomIdentifierValue customIdentifierValue, JsonSerializerOptions options)
  {
    writer.WriteStringValue(customIdentifierValue.Value);
  }
}
