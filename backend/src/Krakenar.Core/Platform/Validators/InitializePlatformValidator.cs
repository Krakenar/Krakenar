using FluentValidation;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Platform.Commands;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Platform.Validators;

public sealed class InitializePlatformValidator : AbstractValidator<InitializePlatformCommand>
{
  public InitializePlatformValidator(IUniqueNameSettings uniqueNameSettings, IPasswordSettings passwordSettings)
  {
    RuleFor(x => x.DefaultLocale).Locale();

    When(x => !string.IsNullOrWhiteSpace(x.Username), () =>
    {
      RuleFor(x => x.Username!).UniqueName(uniqueNameSettings);
      RuleFor(x => x.Password).NotEmpty();
    });
    When(x => !string.IsNullOrWhiteSpace(x.Password), () =>
    {
      RuleFor(x => x.Username).NotEmpty();
      RuleFor(x => x.Password!).Password(passwordSettings);
    });
  }
}
