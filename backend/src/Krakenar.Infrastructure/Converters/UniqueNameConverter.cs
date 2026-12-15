using Krakenar.Core;
using Krakenar.Core.Settings;

namespace Krakenar.Infrastructure.Converters;

public sealed class UniqueNameConverter : JsonConverter<UniqueName>
{
  public override UniqueName? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    string? value = reader.GetString();
    if (string.IsNullOrWhiteSpace(value))
    {
      return null;
    }

    UniqueNameSettings settings = new(allowedCharacters: null);
    return new UniqueName(settings, value);
  }

  public override void Write(Utf8JsonWriter writer, UniqueName uniqueName, JsonSerializerOptions options)
  {
    writer.WriteStringValue(uniqueName.Value);
  }
}
