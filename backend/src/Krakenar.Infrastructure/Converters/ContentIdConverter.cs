using Krakenar.Core.Contents;

namespace Krakenar.Infrastructure.Converters;

public sealed class ContentIdConverter : JsonConverter<ContentId>
{
  public override ContentId? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    string? value = reader.GetString();
    return string.IsNullOrWhiteSpace(value) ? null : new ContentId(value);
  }

  public override void Write(Utf8JsonWriter writer, ContentId contentId, JsonSerializerOptions options)
  {
    writer.WriteStringValue(contentId.Value);
  }
}
