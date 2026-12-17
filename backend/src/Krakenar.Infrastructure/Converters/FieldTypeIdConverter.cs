using Krakenar.Core.Fields;

namespace Krakenar.Infrastructure.Converters;

public sealed class FieldTypeIdConverter : JsonConverter<FieldTypeId>
{
  public override FieldTypeId? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    string? value = reader.GetString();
    return string.IsNullOrWhiteSpace(value) ? null : new FieldTypeId(value);
  }

  public override void Write(Utf8JsonWriter writer, FieldTypeId fieldTypeId, JsonSerializerOptions options)
  {
    writer.WriteStringValue(fieldTypeId.Value);
  }
}
