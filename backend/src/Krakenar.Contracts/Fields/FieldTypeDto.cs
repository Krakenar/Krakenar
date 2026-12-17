using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Contracts.Realms;

namespace Krakenar.Contracts.Fields;

public class FieldTypeDto : IAggregateDto
{
  public Guid Id { get; set; }
  public long Version { get; set; }

  public RealmDto? Realm { get; set; }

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

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }

  public override bool Equals(object? obj) => obj is FieldTypeDto fieldType && fieldType.Realm?.Id == Realm?.Id && fieldType.Id == Id;
  public override int GetHashCode() => HashCode.Combine(Realm?.Id, Id);
  public override string ToString() => $"{DisplayName ?? UniqueName} | {base.ToString()} (Id={Id})";
}
