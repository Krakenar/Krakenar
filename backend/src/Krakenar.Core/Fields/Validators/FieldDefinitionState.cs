namespace Krakenar.Core.Fields.Validators;

public sealed record FieldDefinitionState(Guid? Id, string? Name)
{
  public static FieldDefinitionState Create(FieldDefinition fieldDefinition) => new(fieldDefinition.Id, fieldDefinition.UniqueName.Value);
  public static FieldDefinitionState Create(Guid id) => new(id, Name: null);
  public static FieldDefinitionState Create(string name) => new(Id: null, name);
}
