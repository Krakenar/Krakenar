using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Contracts.Fields;

public class PublishedFieldTypeDto
{
  public Guid Id { get; set; }

  public string UniqueName { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }

  public DataType DataType { get; set; }
  public BooleanSettingsDto? Boolean { get; set; }
  public DateTimeSettingsDto? DateTime { get; set; }
  public NumberSettingsDto? Number { get; set; }
  public RelatedContentSettingsDto? RelatedContent { get; set; }
  public RichTextSettingsDto? RichText { get; set; }
  public SelectSettingsDto? Select { get; set; }
  public StringSettingsDto? String { get; set; }
  public TagsSettingsDto? Tags { get; set; }

  public override bool Equals(object? obj) => obj is PublishedFieldTypeDto fieldType && fieldType.Id == Id;
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString() => $"{DisplayName ?? UniqueName} | {base.ToString()} (Id={Id})";
}
