using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.Core.Fields;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class UniqueIndexEntity : IRealmScopedEntity
{
  public const int MaximumLength = byte.MaxValue;
  private const char KeySeparator = '|';

  public int UniqueIndexId { get; private set; }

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

  public string Key { get; private set; } = string.Empty;
  public string Value { get; private set; } = string.Empty;
  public string ValueNormalized { get; private set; } = string.Empty;

  public UniqueIndexEntity(ContentLocaleEntity locale, int fieldTypeId, FieldDefinitionEntity fieldDefinition, ContentStatus status, string value)
  {
    ContentEntity content = locale.Content ?? throw new ArgumentException("The content is required.", nameof(locale));
    RealmId = content.RealmId;

    ContentTypeId = locale.ContentTypeId;

    Content = content;
    ContentId = locale.ContentId;

    LanguageId = locale.LanguageId;

    ContentLocale = locale;
    ContentLocaleId = locale.ContentLocaleId;

    FieldTypeId = fieldTypeId;
    FieldDefinitionId = fieldDefinition.FieldDefinitionId;

    Status = status;

    Update(fieldDefinition, value);
  }

  private UniqueIndexEntity()
  {
  }

  public static string CreateKey(KeyValuePair<Guid, FieldValue> fieldValue) => CreateKey(fieldValue.Key, fieldValue.Value.Value);
  public static string CreateKey(Guid fieldDefinitionId, string fieldValue) => string.Join(
    KeySeparator,
    StringHelper.ToBase64Url(fieldDefinitionId),
    Normalize(fieldValue.Truncate(MaximumLength)));
  private static string Normalize(string value) => value.ToUpperInvariant();

  public void Update(FieldDefinitionEntity fieldDefinition, string value)
  {
    Key = CreateKey(fieldDefinition.Id, value);
    Value = value.Truncate(MaximumLength);
    ValueNormalized = Normalize(Value);
  }
}
