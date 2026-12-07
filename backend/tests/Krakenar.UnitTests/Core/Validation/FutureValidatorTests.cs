using FluentValidation;

namespace Krakenar.Core.Validation;

[Trait(Traits.Category, Categories.Unit)]
public class FutureValidatorTests
{
  private static readonly DateTime _moment = new(2020, 6, 15, 12, 0, 0, DateTimeKind.Utc);

  private readonly ValidationContext<FutureValidatorTests> _context;
  private readonly FutureValidator<FutureValidatorTests> _validator = new(_moment);

  public FutureValidatorTests()
  {
    _context = new ValidationContext<FutureValidatorTests>(this);
  }

  [Fact(DisplayName = "GetDefaultMessageTemplate: it should return the correct default message template.")]
  public void Given_Validator_When_GetDefaultMessageTemplate_Then_CorrectMessage()
  {
    Assert.Equal(
      "'{PropertyName}' must be a date and time set in the future.",
      _validator.GetDefaultMessageTemplate(errorCode: string.Empty));
    Assert.Equal(_moment, _validator.Moment);
  }

  [Fact(DisplayName = "IsValid: it should accept only a value strictly after the moment.")]
  public void Given_Value_When_IsValid_Then_ComparedInUniversalTime()
  {
    Assert.True(_validator.IsValid(_context, _moment.AddTicks(1)));
    Assert.False(_validator.IsValid(_context, _moment));
    Assert.False(_validator.IsValid(_context, _moment.AddTicks(-1)));
  }
}
