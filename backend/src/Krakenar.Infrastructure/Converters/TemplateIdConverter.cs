using Krakenar.Core.Templates;

namespace Krakenar.Infrastructure.Converters;

public sealed class TemplateIdConverter : JsonConverter<TemplateId>
{
  public override TemplateId? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    string? value = reader.GetString();
    return string.IsNullOrWhiteSpace(value) ? null : new TemplateId(value);
  }

  public override void Write(Utf8JsonWriter writer, TemplateId templateId, JsonSerializerOptions options)
  {
    writer.WriteStringValue(templateId.Value);
  }
}
