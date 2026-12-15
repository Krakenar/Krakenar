using Krakenar.Core.Realms;

namespace Krakenar.Infrastructure.Converters;

public sealed class RealmIdConverter : JsonConverter<RealmId>
{
  public override RealmId? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    string? value = reader.GetString();
    return string.IsNullOrWhiteSpace(value) ? null : new RealmId(value);
  }

  public override void Write(Utf8JsonWriter writer, RealmId realmId, JsonSerializerOptions options)
  {
    writer.WriteStringValue(realmId.Value);
  }
}
