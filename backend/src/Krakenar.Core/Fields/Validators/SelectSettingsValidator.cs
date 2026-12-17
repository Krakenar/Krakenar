using FluentValidation;
using Krakenar.Contracts.Fields.Settings;

namespace Krakenar.Core.Fields.Validators;

public sealed class SelectSettingsValidator : AbstractValidator<ISelectSettings>
{
  public SelectSettingsValidator()
  {
    RuleForEach(x => x.Options).SetValidator(new SelectOptionValidator());
  }
}
