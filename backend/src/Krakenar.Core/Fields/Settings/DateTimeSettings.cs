using FluentValidation;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Validators;
using Logitar;

namespace Krakenar.Core.Fields.Settings;

public sealed record DateTimeSettings : FieldTypeSettings, IDateTimeSettings
{
  [JsonIgnore]
  public override DataType DataType { get; } = DataType.DateTime;

  public DateTime? MinimumValue { get; }
  public DateTime? MaximumValue { get; }

  public DateTimeSettings(DateTime? minimumValue = null, DateTime? maximumValue = null)
  {
    MinimumValue = minimumValue?.AsUniversalTime();
    MaximumValue = maximumValue?.AsUniversalTime();
    new DateTimeSettingsValidator().ValidateAndThrow(this);
  }

  public static DateTimeSettings Create(IDateTimeSettings dateTime) => new(dateTime.MinimumValue, dateTime.MaximumValue);
}
