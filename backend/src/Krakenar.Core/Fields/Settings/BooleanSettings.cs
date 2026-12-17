using FluentValidation;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Validators;

namespace Krakenar.Core.Fields.Settings;

public sealed record BooleanSettings : FieldTypeSettings, IBooleanSettings
{
  [JsonIgnore]
  public override DataType DataType { get; } = DataType.Boolean;

  public BooleanSettings()
  {
    new BooleanSettingsValidator().ValidateAndThrow(this);
  }

  public static BooleanSettings Create(IBooleanSettings _) => new();
}
