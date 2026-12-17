using FluentValidation;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Fields.Validators;

public sealed class CreateOrReplaceFieldTypeValidator : AbstractValidator<CreateOrReplaceFieldTypePayload>
{
  public CreateOrReplaceFieldTypeValidator(IUniqueNameSettings uniqueNameSettings)
  {
    RuleFor(x => x.UniqueName).UniqueName(uniqueNameSettings);
    When(x => !string.IsNullOrWhiteSpace(x.DisplayName), () => RuleFor(x => x.DisplayName!).DisplayName());
    When(x => !string.IsNullOrWhiteSpace(x.Description), () => RuleFor(x => x.Description!).Description());

    When(x => x.Boolean is not null, () => RuleFor(x => x.Boolean!).SetValidator(new BooleanSettingsValidator()));
    When(x => x.DateTime is not null, () => RuleFor(x => x.DateTime!).SetValidator(new DateTimeSettingsValidator()));
    When(x => x.Number is not null, () => RuleFor(x => x.Number!).SetValidator(new NumberSettingsValidator()));
    When(x => x.RelatedContent is not null, () => RuleFor(x => x.RelatedContent!).SetValidator(new RelatedContentSettingsValidator()));
    When(x => x.RichText is not null, () => RuleFor(x => x.RichText!).SetValidator(new RichTextSettingsValidator()));
    When(x => x.Select is not null, () => RuleFor(x => x.Select!).SetValidator(new SelectSettingsValidator()));
    When(x => x.String is not null, () => RuleFor(x => x.String!).SetValidator(new StringSettingsValidator()));
    When(x => x.Tags is not null, () => RuleFor(x => x.Tags!).SetValidator(new TagsSettingsValidator()));

    RuleFor(x => x).Must(payload => GetDataType(payload).HasValue)
      .WithErrorCode("DataTypeValidator")
      .WithMessage($"Exactly one of the following properties must be provided: {string.Join(", ", Enum.GetNames<DataType>())}.");
  }

  public CreateOrReplaceFieldTypeValidator(FieldType fieldType)
  {
    switch (fieldType.DataType)
    {
      case DataType.Boolean:
        RuleFor(x => x.Boolean).NotNull();
        break;
      case DataType.DateTime:
        RuleFor(x => x.DateTime).NotNull();
        break;
      case DataType.Number:
        RuleFor(x => x.Number).NotNull();
        break;
      case DataType.RelatedContent:
        RuleFor(x => x.RelatedContent).NotNull();
        break;
      case DataType.RichText:
        RuleFor(x => x.RichText).NotNull();
        break;
      case DataType.Select:
        RuleFor(x => x.Select).NotNull();
        break;
      case DataType.String:
        RuleFor(x => x.String).NotNull();
        break;
      case DataType.Tags:
        RuleFor(x => x.Tags).NotNull();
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

  private static DataType? GetDataType(CreateOrReplaceFieldTypePayload payload)
  {
    List<DataType> types = new(capacity: 8);
    if (payload.Boolean is not null)
    {
      types.Add(DataType.Boolean);
    }
    if (payload.DateTime is not null)
    {
      types.Add(DataType.DateTime);
    }
    if (payload.Number is not null)
    {
      types.Add(DataType.Number);
    }
    if (payload.RelatedContent is not null)
    {
      types.Add(DataType.RelatedContent);
    }
    if (payload.RichText is not null)
    {
      types.Add(DataType.RichText);
    }
    if (payload.Select is not null)
    {
      types.Add(DataType.Select);
    }
    if (payload.String is not null)
    {
      types.Add(DataType.String);
    }
    if (payload.Tags is not null)
    {
      types.Add(DataType.Tags);
    }
    return types.Count == 1 ? types.Single() : null;
  }
}
