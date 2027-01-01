using FluentValidation;
using Logitar;

namespace Krakenar.Core.Users;

[Trait(Traits.Category, Categories.Unit)]
public class BirthdateTests
{
  [Fact(DisplayName = "It should accept a date in the past and compare that value.")]
  public void Given_PastDate_When_ctor_Then_Created()
  {
    DateTime value = new(1990, 4, 5, 0, 0, 0, DateTimeKind.Utc);
    Birthdate birthdate = new(value);
    Birthdate same = Birthdate.TryCreate(value)!;

    Assert.Equal(value, birthdate.Value);
    Assert.Equal(value.ToISOString(), birthdate.ToString());
    Assert.Equal(birthdate, same);
    Assert.Equal(birthdate.GetHashCode(), same.GetHashCode());
    Assert.False(birthdate.Equals(value));
  }

  [Fact(DisplayName = "TryCreate: it should return null when the value is missing.")]
  public void Given_Null_When_TryCreate_Then_Null()
  {
    Assert.Null(Birthdate.TryCreate(null));
  }

  [Fact(DisplayName = "It should reject a date in the future.")]
  public void Given_FutureDate_When_ctor_Then_ValidationException()
  {
    DateTime value = DateTime.UtcNow.AddDays(1);

    ValidationException exception = Assert.Throws<ValidationException>(() => new Birthdate(value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "PastValidator");
  }
}
