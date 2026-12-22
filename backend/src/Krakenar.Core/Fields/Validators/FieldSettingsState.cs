namespace Krakenar.Core.Fields.Validators;

public record FieldSettingsState<T>(Guid? Id, string? Name, T Settings) : FieldDefinitionState(Id, Name)
{
  public static FieldSettingsState<T> Create(FieldDefinition fieldDefinition, T settings)
    => new(fieldDefinition.Id, fieldDefinition.UniqueName.Value, settings);
}
