using FluentValidation;
using Krakenar.Contracts.Contacts;
using Logitar;

namespace Krakenar.Core.Contacts;

[Trait(Traits.Category, Categories.Unit)]
public class PhoneTests
{
  [Theory(DisplayName = "It should trim the number and upper-case the country code.")]
  [InlineData("+15148454636", "CA", null, false)]
  [InlineData("  (514) 845-4636  ", " ca ", "12345", true)]
  public void Given_Components_When_ctor_Then_Normalized(string number, string? countryCode, string? extension, bool isVerified)
  {
    Phone phone = new(number, countryCode, extension, isVerified);

    Assert.Equal(countryCode?.CleanTrim()?.ToUpperInvariant(), phone.CountryCode);
    Assert.Equal(number.Trim(), phone.Number);
    Assert.Equal(extension?.CleanTrim(), phone.Extension);
    Assert.Equal(isVerified, phone.IsVerified);
    Assert.Equal(phone.FormatToE164(), phone.ToString());
  }

  [Fact(DisplayName = "TryCreate: it should return null when the payload is missing.")]
  public void Given_Null_When_TryCreate_Then_Null()
  {
    Assert.Null(Phone.TryCreate(null));
  }

  [Fact(DisplayName = "TryCreate: it should create a phone from a payload.")]
  public void Given_Payload_When_TryCreate_Then_Created()
  {
    Phone phone = Phone.TryCreate(new PhonePayload("  (514) 845-4636  ", " ca ", " 123 ", isVerified: true))!;

    Assert.Equal("CA", phone.CountryCode);
    Assert.Equal("(514) 845-4636", phone.Number);
    Assert.Equal("123", phone.Extension);
    Assert.True(phone.IsVerified);
  }

  [Fact(DisplayName = "It should treat a white-space country code or extension as missing.")]
  public void Given_WhiteSpaceOptional_When_ctor_Then_Null()
  {
    Phone phone = new("+15148454636", "  ", "  ");

    Assert.Null(phone.CountryCode);
    Assert.Null(phone.Extension);
  }

  [Theory(DisplayName = "It should reject an empty number.")]
  [InlineData("")]
  [InlineData("  ")]
  public void Given_EmptyNumber_When_ctor_Then_ValidationException(string number)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new Phone(number));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "NotEmptyValidator" && error.PropertyName == "Number");
  }

  [Fact(DisplayName = "It should reject a number that is not a valid phone.")]
  public void Given_InvalidNumber_When_ctor_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new Phone("+15148454636+12345", "CA", "12345"));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "PhoneValidator");
  }

  [Fact(DisplayName = "It should reject a value that is too long.")]
  public void Given_TooLong_When_ctor_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(
      () => new Phone(new string('0', Phone.NumberMaximumLength + 1), "CAD", new string('0', Phone.ExtensionMaximumLength + 1)));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "ExactLengthValidator" && error.PropertyName == "CountryCode");
    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator" && error.PropertyName == "Number");
    Assert.Contains(exception.Errors, error => error.ErrorCode == "MaximumLengthValidator" && error.PropertyName == "Extension");
  }

  [Fact(DisplayName = "It should compare the country code, the number and the extension.")]
  public void Given_Phones_When_Equals_Then_Compared()
  {
    Phone left = new("(514) 845-4636", "CA", "123", isVerified: false);
    Phone same = new("(514) 845-4636", "CA", "123", isVerified: true);
    Phone other = new("(514) 845-4636", "CA", "999");

    Assert.Equal(left, same);
    Assert.Equal(left.GetHashCode(), same.GetHashCode());
    Assert.NotEqual(left, other);
  }
}
