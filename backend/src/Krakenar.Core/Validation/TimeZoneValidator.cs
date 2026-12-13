using FluentValidation;
using FluentValidation.Validators;
using Krakenar.Core.Localization;

namespace Krakenar.Core.Validation;

public sealed class TimeZoneValidator<T> : IPropertyValidator<T, string>
{
  public string Name { get; } = "TimeZoneValidator";

  public string GetDefaultMessageTemplate(string errorCode)
  {
    return "'{PropertyName}' must correspond to a valid tz database entry ID.";
  }

  public bool IsValid(ValidationContext<T> context, string value) => LocalizationHelper.IsValidTimeZone(value);
}
