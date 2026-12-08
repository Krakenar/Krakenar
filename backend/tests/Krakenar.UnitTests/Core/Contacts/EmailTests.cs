using FluentValidation;
using Krakenar.Contracts.Contacts;

namespace Krakenar.Core.Contacts;

[Trait(Traits.Category, Categories.Unit)]
public class EmailTests
{
  [Theory(DisplayName = "It should trim the address and keep the verification flag.")]
  [InlineData("info@test.com", false)]
  [InlineData("  admin@test.com  ", true)]
  public void Given_Address_When_ctor_Then_Trimmed(string address, bool isVerified)
  {
    Email email = new(address, isVerified);

    Assert.Equal(address.Trim(), email.Address);
    Assert.Equal(address.Trim().ToUpperInvariant(), email.Normalized);
    Assert.Equal(isVerified, email.IsVerified);
    Assert.Equal(email.Address, email.ToString());
  }

  [Fact(DisplayName = "TryCreate: it should return null when the payload is missing.")]
  public void Given_Null_When_TryCreate_Then_Null()
  {
    Assert.Null(Email.TryCreate(null));
  }

  [Fact(DisplayName = "TryCreate: it should create an email from a payload.")]
  public void Given_Payload_When_TryCreate_Then_Created()
  {
    Email email = Email.TryCreate(new EmailPayload("  ada@example.com  ", isVerified: true))!;

    Assert.Equal("ada@example.com", email.Address);
    Assert.True(email.IsVerified);
  }

  [Theory(DisplayName = "It should reject an empty address.")]
  [InlineData("")]
  [InlineData("  ")]
  public void Given_Empty_When_ctor_Then_ValidationException(string address)
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new Email(address));

    Assert.Contains(exception.Errors, error => error.PropertyName == "Address" && error.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "It should reject an address that is not an email.")]
  public void Given_Invalid_When_ctor_Then_ValidationException()
  {
    ValidationException exception = Assert.Throws<ValidationException>(() => new Email("aa@@bb..cc"));

    Assert.Contains(exception.Errors, error => error.PropertyName == "Address" && error.ErrorCode == "EmailValidator");
  }

  [Fact(DisplayName = "It should reject an address that is too long.")]
  public void Given_TooLong_When_ctor_Then_ValidationException()
  {
    string address = new string('a', Email.MaximumLength) + "@example.com";

    ValidationException exception = Assert.Throws<ValidationException>(() => new Email(address));

    Assert.Contains(exception.Errors, error => error.PropertyName == "Address" && error.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "It should compare the address and ignore verification.")]
  public void Given_Emails_When_Equals_Then_ComparedWithoutVerification()
  {
    Email left = new("ada@example.com", isVerified: false);
    Email same = new("ada@example.com", isVerified: true);
    Email other = new("guest@example.com");

    Assert.Equal(left, same);
    Assert.Equal(left.GetHashCode(), same.GetHashCode());
    Assert.NotEqual(left, other);
  }

  [Fact(DisplayName = "Normalize: it should trim and upper-case with the invariant culture.")]
  public void Given_Value_When_Normalize_Then_InvariantUpper()
  {
    Assert.Equal("ADA@EXAMPLE.COM", Email.Normalize("  ada@example.com  "));
  }
}
