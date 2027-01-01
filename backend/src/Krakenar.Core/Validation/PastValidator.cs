using FluentValidation;
using FluentValidation.Validators;
using Logitar;

namespace Krakenar.Core.Validation;

public sealed class PastValidator<T> : IPropertyValidator<T, DateTime>
{
  public DateTime Moment { get; }
  public string Name { get; } = "PastValidator";

  public PastValidator(DateTime? moment = null)
  {
    Moment = moment?.AsUniversalTime() ?? DateTime.UtcNow;
  }

  public string GetDefaultMessageTemplate(string errorCode)
  {
    return "'{PropertyName}' must be a date and time set in the past.";
  }

  public bool IsValid(ValidationContext<T> context, DateTime value)
  {
    return value.AsUniversalTime() < Moment;
  }
}
