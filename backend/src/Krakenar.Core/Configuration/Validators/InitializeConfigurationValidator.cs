using FluentValidation;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Configuration.Commands;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Configuration.Validators;

public sealed class InitializeConfigurationValidator : AbstractValidator<InitializeConfigurationCommand>
{
  public InitializeConfigurationValidator(IUniqueNameSettings uniqueNameSettings, IPasswordSettings passwordSettings)
  {
    RuleFor(x => x.DefaultLocale).Locale();
    RuleFor(x => x.UniqueName).UniqueName(uniqueNameSettings);
    RuleFor(x => x.Password).Password(passwordSettings);
  }
}
