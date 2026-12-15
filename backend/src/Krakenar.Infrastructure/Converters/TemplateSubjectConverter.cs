using Krakenar.Core.Templates;

namespace Krakenar.Infrastructure.Converters;

public sealed class TemplateSubjectConverter : JsonConverter<TemplateSubject>
{
  public override TemplateSubject? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    return TemplateSubject.TryCreate(reader.GetString());
  }

  public override void Write(Utf8JsonWriter writer, TemplateSubject templateSubject, JsonSerializerOptions options)
  {
    writer.WriteStringValue(templateSubject.Value);
  }
}
