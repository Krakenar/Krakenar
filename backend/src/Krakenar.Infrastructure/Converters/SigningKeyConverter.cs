using Krakenar.Core.Tokens;

namespace Krakenar.Infrastructure.Converters;

public sealed class SigningKeyConverter : JsonConverter<SigningKey>
{
  public override SigningKey? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    return SigningKey.TryCreate(reader.GetString());
  }

  public override void Write(Utf8JsonWriter writer, SigningKey signingKey, JsonSerializerOptions options)
  {
    writer.WriteStringValue(signingKey.Value);
  }
}
