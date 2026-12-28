using FluentValidation;
using FluentValidation.Results;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Contacts.Validators;
using Krakenar.Core.Validation;

namespace Krakenar.Web;

public static class QueryParameterValidator
{
  public static void ValidateCustomIdentifierValue(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    Validate(attemptedValue, propertyName, r => r.CustomIdentifierValue());
  }

  public static void ValidateId(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    Validate(
      attemptedValue,
      propertyName,
      r => r.NotEmpty()
        .MaximumLength(byte.MaxValue)
        .Must(x => Guid.TryParse(x, out _)).WithErrorCode("IdValidator").WithMessage("The specified value is not a valid identifier."));
  }

  public static void ValidateIdOrLocale(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    if (!IsValidId(attemptedValue))
    {
      ValidateLocale(attemptedValue, propertyName);
    }
  }

  public static void ValidateIdOrUniqueName(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    if (!IsValidId(attemptedValue))
    {
      ValidateUniqueName(attemptedValue, propertyName);
    }
  }

  public static void ValidateIdentifier(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    Validate(attemptedValue, propertyName, r => r.Identifier());
  }

  public static void ValidateLocale(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    Validate(attemptedValue, propertyName, r => r.Locale());
  }

  public static void ValidateSlug(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    Validate(attemptedValue, propertyName, r => r.Slug());
  }

  public static void ValidateUniqueName(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    UniqueNameSettingsDto settings = new(allowedCharacters: null);
    Validate(attemptedValue, propertyName, r => r.UniqueName(settings));
  }

  public static void ValidateUniqueNameOrEmailAddress(string? attemptedValue, [CallerArgumentExpression(nameof(attemptedValue))] string? propertyName = null)
  {
    EmailDto email = new(attemptedValue ?? string.Empty);
    ValidationResult result = new EmailValidator().Validate(email);
    if (!result.IsValid)
    {
      ValidateUniqueName(attemptedValue, propertyName);
    }
  }

  private static bool IsValidId(string? value) => !string.IsNullOrWhiteSpace(value) && value.Length <= byte.MaxValue && Guid.TryParse(value, out _);

  private static void Validate(string? attemptedValue, string? propertyName, Func<IRuleBuilder<string, string>, IRuleBuilderOptions<string, string>> configure)
  {
    InlineValidator<string> validator = new()
    {
      RuleLevelCascadeMode = CascadeMode.Stop
    };
    configure(validator.RuleFor(x => x)).OverridePropertyName(propertyName);
    validator.ValidateAndThrow(attemptedValue ?? string.Empty);
  }
}
