using Krakenar.Core.Messages;

namespace Krakenar.Infrastructure.Converters;

public sealed class VariableValueConverter : JsonConverter<VariableValue>
{
  public override VariableValue? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    return VariableValue.TryCreate(reader.GetString());
  }

  public override void Write(Utf8JsonWriter writer, VariableValue variableValue, JsonSerializerOptions options)
  {
    writer.WriteStringValue(variableValue.Value);
  }
}
