using FluentValidation;
using Krakenar.Contracts.Search;

namespace Krakenar.Core.Validation;

public class TextSearchValidator : AbstractValidator<TextSearch>
{
  public const int MaximumCount = 10;
  public const int MinimumLength = 2;
  public const int MaximumLength = 100;

  public TextSearchValidator()
  {
    RuleFor(x => x.Terms).Must(terms => terms.Count <= MaximumCount)
      .WithErrorCode("TermsValidator")
      .WithMessage($"'{{PropertyName}}' may only include up to {MaximumCount} terms.");
    RuleForEach(x => x.Terms).Cascade(CascadeMode.Stop)
      .NotEmpty()
      .Must(HaveValidEscape)
        .WithErrorCode("TermSyntaxValidator")
        .WithMessage("'{PropertyName}' contains an incomplete escape sequence.")
      .Must(HaveMinimumLength)
        .WithErrorCode("MinimumTermLengthValidator")
        .WithMessage($"'{{PropertyName}}' must contain at least {MinimumLength} searchable characters.")
      .MaximumLength(MaximumLength);

    RuleFor(x => x.Mode).IsInEnum();
  }

  protected virtual bool HaveValidEscape(string term)
  {
    int count = 0;
    for (int i = term.Length - 1; i >= 0 && term[i] == '\\'; i--)
    {
      count++;
    }
    return count % 2 == 0;
  }

  protected virtual bool HaveMinimumLength(string term)
  {
    int length = 0;
    int last = term.Length - 1;
    bool escaped = false;

    for (int i = 0; i < term.Length; i++)
    {
      char c = term[i];

      if (escaped)
      {
        length++;
        escaped = false;
        continue;
      }

      switch (c)
      {
        case '\\':
          if (i == last)
          {
            return false;
          }
          escaped = true;
          break;
        case '*':
        case '?':
          break;
        case '^':
          if (i > 0)
          {
            length++;
          }
          break;
        case '$':
          if (i < last)
          {
            length++;
          }
          break;
        default:
          length++;
          break;
      }
    }

    return length >= MinimumLength;
  }
}
