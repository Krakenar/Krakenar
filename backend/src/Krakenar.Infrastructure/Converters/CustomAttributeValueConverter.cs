using Krakenar.Core;

namespace Krakenar.Infrastructure.Converters;

public sealed class CustomAttributeValueConverter : JsonConverter<CustomAttributeValue>
{
  public override CustomAttributeValue? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    return CustomAttributeValue.TryCreate(reader.GetString());
  }

  public override void Write(Utf8JsonWriter writer, CustomAttributeValue customAttributeValue, JsonSerializerOptions options)
  {
    writer.WriteStringValue(customAttributeValue.Value);
  }
}
