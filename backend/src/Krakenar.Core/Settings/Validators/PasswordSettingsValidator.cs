using FluentValidation;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Passwords;

namespace Krakenar.Core.Settings.Validators;

public sealed class PasswordSettingsValidator : AbstractValidator<IPasswordSettings>
{
  public PasswordSettingsValidator()
  {
    RuleFor(x => x.RequiredLength).GreaterThanOrEqualTo(x => GetMinimumLength(x)).LessThanOrEqualTo(Password.MaximumLength);
    RuleFor(x => x.RequiredUniqueChars).LessThanOrEqualTo(x => x.RequiredLength);
    RuleFor(x => x.HashingStrategy).NotEmpty().MaximumLength(byte.MaxValue);
  }

  private static int GetMinimumLength(IPasswordSettings settings)
  {
    int minimumLength = 0;
    if (settings.RequireNonAlphanumeric)
    {
      minimumLength++;
    }
    if (settings.RequireLowercase)
    {
      minimumLength++;
    }
    if (settings.RequireUppercase)
    {
      minimumLength++;
    }
    if (settings.RequireDigit)
    {
      minimumLength++;
    }
    return minimumLength < 1 ? 1 : minimumLength;
  }
}
