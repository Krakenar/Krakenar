using FluentValidation;
using TimeZone = Krakenar.Core.Localization.TimeZone;

namespace Krakenar.Core.Localization;

[Trait(Traits.Category, Categories.Unit)]
public class TimeZoneTests
{
  [Fact(DisplayName = "It should accept a tz database entry and compare it by its identifier.")]
  public void Given_Id_When_ctor_Then_Created()
  {
    TimeZone timeZone = new("America/Toronto");
    TimeZone same = TimeZone.TryCreate("America/Toronto")!;

    Assert.Equal("America/Toronto", timeZone.Id);
    Assert.Equal(timeZone, same);
    Assert.Equal(timeZone.GetHashCode(), same.GetHashCode());
    Assert.Equal("America/Toronto", timeZone.ToString());
    Assert.False(timeZone.Equals(timeZone.Id));
  }

  [Theory(DisplayName = "TryCreate: it should return null when the value is missing.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  public void Given_Empty_When_TryCreate_Then_Null(string? value)
  {
    Assert.Null(TimeZone.TryCreate(value));
  }

  [Fact(DisplayName = "It should reject an unknown tz database entry.")]
  public void Given_UnknownId_When_ctor_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new TimeZone("Mars/Phobos"));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "TimeZoneValidator");
  }

  [Fact(DisplayName = "It should look up the original identifier, including its surrounding white space.")]
  public void Given_PaddedId_When_ctor_Then_ArgumentOutOfRangeException()
  {
    Assert.Throws<ArgumentOutOfRangeException>(() => new TimeZone("  America/Toronto  "));
  }

  [Fact(DisplayName = "It should reject an identifier longer than the maximum.")]
  public void Given_TooLong_When_ctor_Then_ValidationException()
  {
    string value = new('a', TimeZone.MaximumLength + 1);

    ValidationException exception = Assert.Throws<ValidationException>(() => new TimeZone(value));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator");
  }
}
