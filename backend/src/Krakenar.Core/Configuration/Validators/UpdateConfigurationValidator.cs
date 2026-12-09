using FluentValidation;
using Krakenar.Contracts.Configuration;
using Krakenar.Core.Settings.Validators;

namespace Krakenar.Core.Configuration.Validators;

public sealed class UpdateConfigurationValidator : AbstractValidator<UpdateConfigurationPayload>
{
  public UpdateConfigurationValidator()
  {
    When(x => x.UniqueNameSettings is not null, () => RuleFor(x => x.UniqueNameSettings!).SetValidator(new UniqueNameSettingsValidator()));
    When(x => x.PasswordSettings is not null, () => RuleFor(x => x.PasswordSettings!).SetValidator(new PasswordSettingsValidator()));
  }
}
