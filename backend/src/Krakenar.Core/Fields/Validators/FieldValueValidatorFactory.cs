using Krakenar.Contracts.Fields;
using Krakenar.Core.Contents;
using Krakenar.Core.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public interface IFieldValueValidatorFactory
{
  IFieldValueValidator Create(FieldDefinition fieldDefinition, FieldType fieldType);
}

public class FieldValueValidatorFactory : IFieldValueValidatorFactory
{
  protected virtual IContentQuerier ContentQuerier { get; }

  public FieldValueValidatorFactory(IContentQuerier contentQuerier)
  {
    ContentQuerier = contentQuerier;
  }

  public virtual IFieldValueValidator Create(FieldDefinition fieldDefinition, FieldType fieldType)
  {
    if (!fieldDefinition.FieldTypeId.Equals(fieldType.Id))
    {
      throw new ArgumentException("The field type must match the field definition.", nameof(fieldType));
    }

    return fieldType.DataType switch
    {
      DataType.Boolean => new BooleanValueValidator(fieldDefinition, (BooleanSettings)fieldType.Settings),
      DataType.DateTime => new DateTimeValueValidator(fieldDefinition, (DateTimeSettings)fieldType.Settings),
      DataType.Number => new NumberValueValidator(fieldDefinition, (NumberSettings)fieldType.Settings),
      DataType.RelatedContent => new RelatedContentValueValidator(ContentQuerier, fieldDefinition, (RelatedContentSettings)fieldType.Settings),
      DataType.RichText => new RichTextValueValidator(fieldDefinition, (RichTextSettings)fieldType.Settings),
      DataType.Select => new SelectValueValidator(fieldDefinition, (SelectSettings)fieldType.Settings),
      DataType.String => new StringValueValidator(fieldDefinition, (StringSettings)fieldType.Settings),
      DataType.Tags => new TagsValueValidator(fieldDefinition, (TagsSettings)fieldType.Settings),
      _ => throw new DataTypeNotSupportedException(fieldType.DataType),
    };
  }
}
