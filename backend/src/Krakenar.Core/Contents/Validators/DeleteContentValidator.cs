using FluentValidation;
using Krakenar.Core.Contents.Commands;

namespace Krakenar.Core.Contents.Validators;

public sealed class DeleteContentValidator : AbstractValidator<DeleteContentCommand>
{
  public DeleteContentValidator()
  {
    When(x => !string.IsNullOrWhiteSpace(x.Language),
      () => RuleFor(x => x.Language!).Must(language => !ContentHelper.IsInvariant(language))
        .WithErrorCode("InvariantLanguageValidator")
        .WithMessage("The invariant content cannot be deleted independently of the content itself."));
  }
}
