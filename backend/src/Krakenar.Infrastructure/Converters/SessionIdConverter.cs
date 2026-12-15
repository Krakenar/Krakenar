using Krakenar.Core.Sessions;

namespace Krakenar.Infrastructure.Converters;

public sealed class SessionIdConverter : JsonConverter<SessionId>
{
  public override SessionId? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    string? value = reader.GetString();
    return string.IsNullOrWhiteSpace(value) ? null : new SessionId(value);
  }

  public override void Write(Utf8JsonWriter writer, SessionId sessionId, JsonSerializerOptions options)
  {
    writer.WriteStringValue(sessionId.Value);
  }
}
