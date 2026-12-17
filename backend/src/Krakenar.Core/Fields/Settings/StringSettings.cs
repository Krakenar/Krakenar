using FluentValidation;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Validators;
using Logitar;

namespace Krakenar.Core.Fields.Settings;

public sealed record StringSettings : FieldTypeSettings, IStringSettings
{
  [JsonIgnore]
  public override DataType DataType { get; } = DataType.String;

  public int? MinimumLength { get; }
  public int? MaximumLength { get; }
  public string? Pattern { get; }

  public StringSettings(int? minimumLength = null, int? maximumLength = null, string? pattern = null)
  {
    MinimumLength = minimumLength;
    MaximumLength = maximumLength;
    Pattern = pattern?.CleanTrim();
    new StringSettingsValidator().ValidateAndThrow(this);
  }

  public static StringSettings Create(IStringSettings @string) => new(@string.MinimumLength, @string.MaximumLength, @string.Pattern);
}
