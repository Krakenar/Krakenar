using Krakenar.Core.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed record SelectOptionState(Guid? Id, string? Name, SelectSettings Settings, string InvalidOption)
  : FieldSettingsState<SelectSettings>(Id, Name, Settings)
{
  public static SelectOptionState Create(FieldSettingsState<SelectSettings> state, string invalidOption)
    => new(state.Id, state.Name, state.Settings, invalidOption);
}
