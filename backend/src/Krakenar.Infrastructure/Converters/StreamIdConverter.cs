using Krakenar.Core;

namespace Krakenar.Infrastructure.Converters;

public sealed class StreamIdConverter : JsonConverter<StreamId>
{
  public override StreamId? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    string? value = reader.GetString();
    return string.IsNullOrWhiteSpace(value) ? null : new StreamId(value);
  }

  public override void Write(Utf8JsonWriter writer, StreamId streamId, JsonSerializerOptions options)
  {
    writer.WriteStringValue(streamId.Value);
  }
}
