using Bogus;
using Krakenar.Core;
using Krakenar.Core.Fields;

namespace Krakenar.Builders;

public class FieldDefinitionBuilder
{
  private readonly Faker _faker = new();

  private Guid? _id;
  private FieldTypeId? _fieldTypeId;
  private bool _isInvariant;
  private bool _isRequired;
  private bool _isIndexed;
  private bool _isUnique;
  private string? _uniqueName;
  private string? _displayName;
  private string? _description;
  private string? _placeholder;

  public FieldDefinitionBuilder WithId(Guid id)
  {
    _id = id;
    return this;
  }

  public FieldDefinitionBuilder WithFieldTypeId(FieldTypeId fieldTypeId)
  {
    _fieldTypeId = fieldTypeId;
    return this;
  }

  public FieldDefinitionBuilder WithIsInvariant(bool isInvariant = true)
  {
    _isInvariant = isInvariant;
    return this;
  }

  public FieldDefinitionBuilder WithIsRequired(bool isRequired = true)
  {
    _isRequired = isRequired;
    return this;
  }

  public FieldDefinitionBuilder WithIsIndexed(bool isIndexed = true)
  {
    _isIndexed = isIndexed;
    return this;
  }

  public FieldDefinitionBuilder WithIsUnique(bool isUnique = true)
  {
    _isUnique = isUnique;
    return this;
  }

  public FieldDefinitionBuilder WithUniqueName(string uniqueName)
  {
    _uniqueName = uniqueName;
    return this;
  }

  public FieldDefinitionBuilder WithDisplayName(string? displayName)
  {
    _displayName = displayName;
    return this;
  }

  public FieldDefinitionBuilder WithDescription(string? description)
  {
    _description = description;
    return this;
  }

  public FieldDefinitionBuilder WithPlaceholder(string? placeholder)
  {
    _placeholder = placeholder;
    return this;
  }

  public FieldDefinition Build()
  {
    return new FieldDefinition(
      _id ?? _faker.Random.Guid(),
      _fieldTypeId ?? FieldTypeId.NewId(realmId: null),
      _isInvariant,
      _isRequired,
      _isIndexed,
      _isUnique,
      new Identifier(_uniqueName ?? $"Field{_faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz")}"),
      DisplayName.TryCreate(_displayName),
      Description.TryCreate(_description),
      Placeholder.TryCreate(_placeholder));
  }
}
