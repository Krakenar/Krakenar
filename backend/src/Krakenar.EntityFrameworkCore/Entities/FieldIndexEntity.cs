using Krakenar.Contracts.Fields;
using Krakenar.Core.Contents;
using Krakenar.Core.Fields;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class FieldIndexEntity
{
  public const int MaximumLength = byte.MaxValue;

  public int FieldIndexId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }

  public ContentTypeEntity? ContentType { get; private set; }
  public int ContentTypeId { get; private set; }

  public ContentEntity? Content { get; private set; }
  public int ContentId { get; private set; }

  public LanguageEntity? Language { get; private set; }
  public int? LanguageId { get; private set; }

  public ContentLocaleEntity? ContentLocale { get; private set; }
  public int ContentLocaleId { get; private set; }

  public FieldTypeEntity? FieldType { get; private set; }
  public int FieldTypeId { get; private set; }

  public FieldDefinitionEntity? FieldDefinition { get; private set; }
  public int FieldDefinitionId { get; private set; }

  public ContentStatus Status { get; private set; }

  public bool? Boolean { get; private set; }
  public DateTime? DateTime { get; private set; }
  public double? Number { get; private set; }
  public string? RelatedContent { get; private set; }
  public string? RichText { get; private set; }
  public string? Select { get; private set; }
  public string? String { get; private set; }
  public string? Tags { get; private set; }

  public FieldIndexEntity(
    //RealmEntity? realm,
    //ContentTypeEntity contentType,
    //LanguageEntity? language,
    //FieldTypeEntity fieldType,
    //FieldDefinitionEntity fieldDefinition,
    //ContentEntity content,
    //ContentLocaleEntity contentLocale,
    ContentStatus status,
    string value)
  {
    //if (realm is not null)
    //{
    //  Realm = realm;
    //  RealmId = realm.RealmId;
    //}

    //ContentType = contentType;
    //ContentTypeId = contentType.ContentTypeId;

    //if (language is not null)
    //{
    //  Language = language;
    //  LanguageId = language.LanguageId;
    //}

    //FieldType = fieldType;
    //FieldTypeId = fieldType.FieldTypeId;

    //FieldDefinition = fieldDefinition;
    //FieldDefinitionId = fieldDefinition.FieldDefinitionId;

    //Content = content;
    //ContentId = content.ContentId;

    //ContentLocale = contentLocale;
    //ContentLocaleId = contentLocale.ContentLocaleId;

    Status = status;

    Update(value);
  }

  private FieldIndexEntity()
  {
  }

  public void Update(string value)
  {
    if (FieldType is null)
    {
      throw new InvalidOperationException($"The {nameof(FieldType)} is required.");
    }

    switch (FieldType.DataType)
    {
      case DataType.Boolean:
        Boolean = bool.Parse(value);
        break;
      case DataType.DateTime:
        DateTime = System.DateTime.Parse(value).AsUniversalTime();
        break;
      case DataType.Number:
        Number = double.Parse(value);
        break;
      case DataType.RelatedContent:
        RelatedContent = value;
        break;
      case DataType.RichText:
        RichText = value;
        break;
      case DataType.Select:
        Select = value;
        break;
      case DataType.String:
        String = value.Truncate(MaximumLength);
        break;
      case DataType.Tags:
        Tags = value;
        break;
      default:
        throw new DataTypeNotSupportedException(FieldType.DataType);
    }
  }
}
