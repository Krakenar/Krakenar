using Krakenar.Core.Roles;

namespace Krakenar.Infrastructure.Converters;

public sealed class RoleIdConverter : JsonConverter<RoleId>
{
  public override RoleId? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    string? value = reader.GetString();
    return string.IsNullOrWhiteSpace(value) ? null : new RoleId(value);
  }

  public override void Write(Utf8JsonWriter writer, RoleId roleId, JsonSerializerOptions options)
  {
    writer.WriteStringValue(roleId.Value);
  }
}
