using FluentValidation;
using FluentValidation.Validators;
using Krakenar.Core.Localization;

namespace Krakenar.Core.Validation;

public sealed class LocaleValidator<T> : IPropertyValidator<T, string>
{
  public string Name { get; } = "LocaleValidator";

  public string GetDefaultMessageTemplate(string errorCode)
  {
    return "'{PropertyName}' must be a valid locale code. It cannot be the invariant culture, nor a user-defined culture.";
  }

  public bool IsValid(ValidationContext<T> context, string value) => LocalizationHelper.IsValidLocale(value);
}
