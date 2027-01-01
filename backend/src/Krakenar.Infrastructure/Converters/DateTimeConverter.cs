using Logitar;

namespace Krakenar.Infrastructure.Converters;

public sealed class DateTimeConverter : JsonConverter<DateTime>
{
  public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    return reader.GetDateTime().AsUniversalTime();
  }

  public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
  {
    writer.WriteStringValue(value.AsUniversalTime());
  }
}
