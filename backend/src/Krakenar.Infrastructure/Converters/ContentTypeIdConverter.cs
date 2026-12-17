using Krakenar.Core.Contents;

namespace Krakenar.Infrastructure.Converters;

public sealed class ContentTypeIdConverter : JsonConverter<ContentTypeId>
{
  public override ContentTypeId? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    string? value = reader.GetString();
    return string.IsNullOrWhiteSpace(value) ? null : new ContentTypeId(value);
  }

  public override void Write(Utf8JsonWriter writer, ContentTypeId contentTypeId, JsonSerializerOptions options)
  {
    writer.WriteStringValue(contentTypeId.Value);
  }
}
