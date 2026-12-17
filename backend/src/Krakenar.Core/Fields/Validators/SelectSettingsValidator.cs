using FluentValidation;
using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed class SelectSettingsValidator : AbstractValidator<SelectSettingsDto>
{
  public SelectSettingsValidator()
  {
    RuleForEach(x => x.Options).SetValidator(new SelectOptionValidator());
  }
}
