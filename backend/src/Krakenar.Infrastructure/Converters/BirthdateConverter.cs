using Krakenar.Core.Users;
using Logitar;

namespace Krakenar.Infrastructure.Converters;

public sealed class BirthdateConverter : JsonConverter<Birthdate>
{
  public override Birthdate? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    return reader.TryGetDateTime(out DateTime value) ? new Birthdate(value.AsUniversalTime()) : null;
  }

  public override void Write(Utf8JsonWriter writer, Birthdate birthdate, JsonSerializerOptions options)
  {
    writer.WriteStringValue(birthdate.Value.AsUniversalTime());
  }
}
