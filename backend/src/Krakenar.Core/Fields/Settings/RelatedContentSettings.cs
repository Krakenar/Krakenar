using FluentValidation;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Validators;

namespace Krakenar.Core.Fields.Settings;

public sealed record RelatedContentSettings : FieldTypeSettings, IRelatedContentSettings
{
  [JsonIgnore]
  public override DataType DataType { get; } = DataType.RelatedContent;

  public Guid ContentTypeId { get; }
  public bool IsMultiple { get; }

  public RelatedContentSettings(Guid contentTypeId, bool isMultiple = false)
  {
    ContentTypeId = contentTypeId;
    IsMultiple = isMultiple;
    new RelatedContentSettingsValidator().ValidateAndThrow(this);
  }

  public static RelatedContentSettings Create(IRelatedContentSettings relatedContent) => new(relatedContent.ContentTypeId, relatedContent.IsMultiple);
}
