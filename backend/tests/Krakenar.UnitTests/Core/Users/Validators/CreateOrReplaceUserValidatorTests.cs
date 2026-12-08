using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Users;

namespace Krakenar.Core.Users.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceUserValidatorTests
{
  private readonly CreateOrReplaceUserValidator _validator = new(new FakeUniqueNameSettings());

  [Fact(DisplayName = "It should accept a profile whose optional fields are absent or white space.")]
  public void Given_UniqueNameOnly_When_Validate_Then_Valid()
  {
    CreateOrReplaceUserPayload payload = new("admin")
    {
      FirstName = "   ",
      Gender = "",
      Locale = null,
      CustomAttributes = []
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a complete profile with contacts.")]
  public void Given_Profile_When_Validate_Then_Valid()
  {
    CreateOrReplaceUserPayload payload = new("admin")
    {
      Address = new AddressPayload("1 Main", "Town", "CA", "H0H 0H0", "QC"),
      Email = new EmailPayload("ada@example.com"),
      Phone = new PhonePayload("(514) 845-4636", "CA"),
      FirstName = "Ada",
      Birthdate = new DateTime(1990, 4, 5, 0, 0, 0, DateTimeKind.Utc),
      Gender = "female",
      Locale = "fr-CA",
      TimeZone = "America/Toronto",
      Picture = "https://example.com/a.png",
      Profile = "https://example.com/ada",
      Website = "https://example.com",
      CustomAttributes = [new CustomAttributeDto("team", "core")]
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject an invalid unique name, contacts, person name, birthdate, locale, time zone, URL and custom attribute.")]
  public void Given_InvalidProfile_When_Validate_Then_Errors()
  {
    CreateOrReplaceUserPayload payload = new("admin user")
    {
      Address = new AddressPayload(" ", " ", "ZZ"),
      Email = new EmailPayload("aa@@bb..cc"),
      Phone = new PhonePayload("not-a-phone", "CA"),
      FirstName = new string('a', PersonName.MaximumLength + 1),
      Birthdate = DateTime.UtcNow.AddDays(1),
      Locale = "not-a-locale",
      TimeZone = "Mars/Phobos",
      Picture = "ftp://example.com/a.png",
      CustomAttributes = [new CustomAttributeDto("1key", "value")]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.UniqueName) && error.ErrorCode == "AllowedCharactersValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains("Street") && error.ErrorCode == "NotEmptyValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains("Address") && error.ErrorCode == "EmailValidator");
    Assert.Contains(result.Errors, error => error.ErrorCode == "PhoneValidator");
    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.FirstName) && error.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, error => error.PropertyName == "Birthdate.Value" && error.ErrorCode == "PastValidator");
    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.Locale) && error.ErrorCode == "LocaleValidator");
    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.TimeZone) && error.ErrorCode == "TimeZoneValidator");
    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.Picture) && error.ErrorCode == "UrlValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains("Key") && error.ErrorCode == "IdentifierValidator");
  }
}
