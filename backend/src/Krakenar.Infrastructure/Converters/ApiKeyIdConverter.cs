using Krakenar.Core.ApiKeys;

namespace Krakenar.Infrastructure.Converters;

public sealed class ApiKeyIdConverter : JsonConverter<ApiKeyId>
{
  public override ApiKeyId? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    string? value = reader.GetString();
    return string.IsNullOrWhiteSpace(value) ? null : new ApiKeyId(value);
  }

  public override void Write(Utf8JsonWriter writer, ApiKeyId apikeyId, JsonSerializerOptions options)
  {
    writer.WriteStringValue(apikeyId.Value);
  }
}
