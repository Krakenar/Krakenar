using FluentValidation;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class PastValidatorTests
{
  private static readonly DateTime _moment = new(2020, 6, 15, 12, 0, 0, DateTimeKind.Utc);

  private readonly ValidationContext<PastValidatorTests> _context;
  private readonly PastValidator<PastValidatorTests> _validator = new(_moment);

  public PastValidatorTests()
  {
    _context = new ValidationContext<PastValidatorTests>(this);
  }

  [Fact(DisplayName = "GetDefaultMessageTemplate: it should return the correct default message template.")]
  public void Given_Validator_When_GetDefaultMessageTemplate_Then_CorrectMessage()
  {
    Assert.Equal(
      "'{PropertyName}' must be a date and time set in the past.",
      _validator.GetDefaultMessageTemplate(errorCode: string.Empty));
    Assert.Equal(_moment, _validator.Moment);
  }

  [Fact(DisplayName = "IsValid: it should accept only a value strictly before the moment.")]
  public void Given_Value_When_IsValid_Then_ComparedInUniversalTime()
  {
    Assert.True(_validator.IsValid(_context, _moment.AddTicks(-1)));
    Assert.False(_validator.IsValid(_context, _moment));
    Assert.False(_validator.IsValid(_context, _moment.AddTicks(1)));
  }
}
