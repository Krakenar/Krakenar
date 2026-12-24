using FluentValidation;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Validators;

namespace Krakenar.Core.Fields.Settings;

public sealed record TagsSettings : FieldTypeSettings, ITagsSettings
{
  [JsonIgnore]
  public override DataType DataType { get; } = DataType.Tags;

  public TagsSettings()
  {
    new TagsSettingsValidator().ValidateAndThrow(this);
  }

  public static TagsSettings Create(ITagsSettings _) => new();
}
