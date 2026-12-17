using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Contracts.Fields;

public record CreateOrReplaceFieldTypePayload
{
  public string UniqueName { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }

  public BooleanSettingsDto? Boolean { get; set; }
  public DateTimeSettingsDto? DateTime { get; set; }
  public NumberSettingsDto? Number { get; set; }
  public RelatedContentSettingsDto? RelatedContent { get; set; }
  public RichTextSettingsDto? RichText { get; set; }
  public SelectSettingsDto? Select { get; set; }
  public StringSettingsDto? String { get; set; }
  public TagsSettingsDto? Tags { get; set; }

  public CreateOrReplaceFieldTypePayload()
  {
  }

  public CreateOrReplaceFieldTypePayload(string uniqueName)
  {
    UniqueName = uniqueName;
  }
}
