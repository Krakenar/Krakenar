using FluentValidation;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Senders.Validators;

public sealed class SearchSendersValidator : AbstractValidator<SearchSendersPayload>
{
  public SearchSendersValidator()
  {
    Include(new SearchValidator<SenderSort>());

    RuleFor(x => x.Kind).IsInEnum();
    RuleFor(x => x.Provider).IsInEnum();
  }
}
