using FluentValidation;
using Krakenar.Contracts.Configuration;
using Krakenar.Core.Settings.Validators;

namespace Krakenar.Core.Configuration.Validators;

public sealed class ReplaceConfigurationValidator : AbstractValidator<ReplaceConfigurationPayload>
{
  public ReplaceConfigurationValidator()
  {
    RuleFor(x => x.UniqueNameSettings).SetValidator(new UniqueNameSettingsValidator());
    RuleFor(x => x.PasswordSettings).SetValidator(new PasswordSettingsValidator());
  }
}
