using FluentValidation;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Fields.Validators;

public sealed class UpdateFieldTypeValidator : AbstractValidator<UpdateFieldTypePayload>
{
  public UpdateFieldTypeValidator(IUniqueNameSettings uniqueNameSettings)
  {
    When(x => !string.IsNullOrWhiteSpace(x.UniqueName), () => RuleFor(x => x.UniqueName!).UniqueName(uniqueNameSettings));
    When(x => !string.IsNullOrWhiteSpace(x.DisplayName?.Value), () => RuleFor(x => x.DisplayName!.Value!).DisplayName());
    When(x => !string.IsNullOrWhiteSpace(x.Description?.Value), () => RuleFor(x => x.Description!.Value!).Description());

    When(x => x.Boolean is not null, () => RuleFor(x => x.Boolean!).SetValidator(new BooleanSettingsValidator()));
    When(x => x.DateTime is not null, () => RuleFor(x => x.DateTime!).SetValidator(new DateTimeSettingsValidator()));
    When(x => x.Number is not null, () => RuleFor(x => x.Number!).SetValidator(new NumberSettingsValidator()));
    When(x => x.RelatedContent is not null, () => RuleFor(x => x.RelatedContent!).SetValidator(new RelatedContentSettingsValidator()));
    When(x => x.RichText is not null, () => RuleFor(x => x.RichText!).SetValidator(new RichTextSettingsValidator()));
    When(x => x.Select is not null, () => RuleFor(x => x.Select!).SetValidator(new SelectSettingsValidator()));
    When(x => x.String is not null, () => RuleFor(x => x.String!).SetValidator(new StringSettingsValidator()));
    When(x => x.Tags is not null, () => RuleFor(x => x.Tags!).SetValidator(new TagsSettingsValidator()));
  }

  public UpdateFieldTypeValidator(FieldType fieldType)
  {
    switch (fieldType.DataType)
    {
      case DataType.Boolean:
      case DataType.DateTime:
      case DataType.Number:
      case DataType.RelatedContent:
      case DataType.RichText:
      case DataType.Select:
      case DataType.String:
      case DataType.Tags:
        break;
      default:
        throw new DataTypeNotSupportedException(fieldType.DataType);
    }

    if (fieldType.DataType != DataType.Boolean)
    {
      RuleFor(x => x.Boolean).Null();
    }
    if (fieldType.DataType != DataType.DateTime)
    {
      RuleFor(x => x.DateTime).Null();
    }
    if (fieldType.DataType != DataType.Number)
    {
      RuleFor(x => x.Number).Null();
    }
    if (fieldType.DataType != DataType.RelatedContent)
    {
      RuleFor(x => x.RelatedContent).Null();
    }
    if (fieldType.DataType != DataType.RichText)
    {
      RuleFor(x => x.RichText).Null();
    }
    if (fieldType.DataType != DataType.Select)
    {
      RuleFor(x => x.Select).Null();
    }
    if (fieldType.DataType != DataType.String)
    {
      RuleFor(x => x.String).Null();
    }
    if (fieldType.DataType != DataType.Tags)
    {
      RuleFor(x => x.Tags).Null();
    }
  }
}
