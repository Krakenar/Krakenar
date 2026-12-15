using Krakenar.Core.Messages;

namespace Krakenar.Infrastructure.Converters;

public sealed class MessageIdConverter : JsonConverter<MessageId>
{
  public override MessageId? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    string? value = reader.GetString();
    return string.IsNullOrWhiteSpace(value) ? null : new MessageId(value);
  }

  public override void Write(Utf8JsonWriter writer, MessageId messageId, JsonSerializerOptions options)
  {
    writer.WriteStringValue(messageId.Value);
  }
}
