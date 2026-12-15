using Krakenar.Core.Senders;

namespace Krakenar.Infrastructure.Converters;

public sealed class SenderIdConverter : JsonConverter<SenderId>
{
  public override SenderId? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    string? value = reader.GetString();
    return string.IsNullOrWhiteSpace(value) ? null : new SenderId(value);
  }

  public override void Write(Utf8JsonWriter writer, SenderId senderId, JsonSerializerOptions options)
  {
    writer.WriteStringValue(senderId.Value);
  }
}
