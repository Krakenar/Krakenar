namespace Krakenar.Core.Fields.Validators;

public abstract record FieldSettingsState : FieldDefinitionState
{
  protected FieldSettingsState(Guid? id, string? name) : base(id, name)
  {
  }

  public static FieldSettingsState<T> Create<T>(FieldDefinition fieldDefinition, T settings)
    => new(fieldDefinition.Id, fieldDefinition.UniqueName.Value, settings);
}

public record FieldSettingsState<T>(Guid? Id, string? Name, T Settings) : FieldSettingsState(Id, Name);
