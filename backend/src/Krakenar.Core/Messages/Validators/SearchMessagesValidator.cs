using FluentValidation;
using Krakenar.Contracts.Messages;
using Krakenar.Core.Validation;

namespace Krakenar.Core.Messages.Validators;

public sealed class SearchMessagesValidator : AbstractValidator<SearchMessagesPayload>
{
  public SearchMessagesValidator()
  {
    Include(new SearchValidator<MessageSort>());

    RuleFor(x => x.Status).IsInEnum();
  }
}
