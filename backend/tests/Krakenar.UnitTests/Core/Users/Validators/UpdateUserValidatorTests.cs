using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Users;

namespace Krakenar.Core.Users.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateUserValidatorTests
{
  private readonly UpdateUserValidator _validator = new(new FakeUniqueNameSettings());

  [Fact(DisplayName = "It should accept a payload whose optional fields are absent.")]
  public void Given_EmptyPayload_When_Validate_Then_Valid()
  {
    UpdateUserPayload payload = new()
    {
      UniqueName = "   ",
      Address = new Optional<AddressPayload>(null),
      Email = new Optional<EmailPayload>(null),
      Phone = new Optional<PhonePayload>(null),
      FirstName = null,
      Birthdate = new Optional<DateTime?>(null),
      Locale = new Optional<string>("   ")
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a present profile with contacts.")]
  public void Given_Profile_When_Validate_Then_Valid()
  {
    UpdateUserPayload payload = new()
    {
      UniqueName = "admin",
      Address = new Optional<AddressPayload>(new AddressPayload("1 Main", "Town", "CA")),
      Email = new Optional<EmailPayload>(new EmailPayload("ada@example.com")),
      Phone = new Optional<PhonePayload>(new PhonePayload("(514) 845-4636", "CA")),
      FirstName = new Optional<string>("Ada"),
      Birthdate = new Optional<DateTime?>(new DateTime(1990, 4, 5, 0, 0, 0, DateTimeKind.Utc)),
      Gender = new Optional<string>("female"),
      Locale = new Optional<string>("fr-CA"),
      TimeZone = new Optional<string>("America/Toronto"),
      Website = new Optional<string>("https://example.com"),
      CustomAttributes = [new CustomAttributeDto("team", "core")]
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject a present value that breaks the same rules as create or replace.")]
  public void Given_InvalidProfile_When_Validate_Then_Errors()
  {
    UpdateUserPayload payload = new()
    {
      UniqueName = "admin user",
      Address = new Optional<AddressPayload>(new AddressPayload(" ", " ", "ZZ")),
      Email = new Optional<EmailPayload>(new EmailPayload("aa@@bb..cc")),
      Phone = new Optional<PhonePayload>(new PhonePayload("not-a-phone", "CA")),
      FirstName = new Optional<string>(new string('a', PersonName.MaximumLength + 1)),
      Birthdate = new Optional<DateTime?>(DateTime.UtcNow.AddDays(1)),
      Locale = new Optional<string>("not-a-locale"),
      TimeZone = new Optional<string>("Mars/Phobos"),
      Picture = new Optional<string>("ftp://example.com/a.png"),
      CustomAttributes = [new CustomAttributeDto("1key", "value")]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.UniqueName) && error.ErrorCode == "AllowedCharactersValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains("Street") && error.ErrorCode == "NotEmptyValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains("Address") && error.ErrorCode == "EmailValidator");
    Assert.Contains(result.Errors, error => error.ErrorCode == "PhoneValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(payload.FirstName)) && error.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(payload.Birthdate)) && error.ErrorCode == "PastValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(payload.Locale)) && error.ErrorCode == "LocaleValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(payload.TimeZone)) && error.ErrorCode == "TimeZoneValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(payload.Picture)) && error.ErrorCode == "UrlValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains("Key") && error.ErrorCode == "IdentifierValidator");
  }
}
