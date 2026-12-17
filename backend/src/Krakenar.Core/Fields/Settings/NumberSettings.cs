using FluentValidation;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Validators;

namespace Krakenar.Core.Fields.Settings;

public sealed record NumberSettings : FieldTypeSettings, INumberSettings
{
  [JsonIgnore]
  public override DataType DataType { get; } = DataType.Number;

  public double? MinimumValue { get; }
  public double? MaximumValue { get; }
  public double? Step { get; }

  public NumberSettings(double? minimumValue = null, double? maximumValue = null, double? step = null)
  {
    MinimumValue = minimumValue;
    MaximumValue = maximumValue;
    Step = step;
    new NumberSettingsValidator().ValidateAndThrow(this);
  }

  public static NumberSettings Create(INumberSettings number) => new(number.MinimumValue, number.MaximumValue, number.Step);
}
