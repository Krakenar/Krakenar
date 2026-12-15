using Krakenar.Core.Passwords;

namespace Krakenar.Infrastructure.Converters;

public sealed class OneTimePasswordIdConverter : JsonConverter<OneTimePasswordId>
{
  public override OneTimePasswordId? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    string? value = reader.GetString();
    return string.IsNullOrWhiteSpace(value) ? null : new OneTimePasswordId(value);
  }

  public override void Write(Utf8JsonWriter writer, OneTimePasswordId oneTimePasswordId, JsonSerializerOptions options)
  {
    writer.WriteStringValue(oneTimePasswordId.Value);
  }
}
