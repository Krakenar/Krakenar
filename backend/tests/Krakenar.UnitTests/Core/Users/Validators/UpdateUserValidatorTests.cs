using FluentValidation.Results;
using Krakenar.Contracts;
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
      FirstName = null,
      Birthdate = new Optional<DateTime?>(null),
      Locale = new Optional<string>("   ")
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a present profile.")]
  public void Given_Profile_When_Validate_Then_Valid()
  {
    UpdateUserPayload payload = new()
    {
      UniqueName = "admin",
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
      FirstName = new Optional<string>(new string('a', PersonName.MaximumLength + 1)),
      Birthdate = new Optional<DateTime?>(DateTime.UtcNow.AddDays(1)),
      Locale = new Optional<string>("not-a-locale"),
      TimeZone = new Optional<string>("Mars/Phobos"),
      Picture = new Optional<string>("ftp://example.com/a.png"),
      CustomAttributes = [new CustomAttributeDto("1key", "value")]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.UniqueName) && error.ErrorCode == "AllowedCharactersValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(payload.FirstName)) && error.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(payload.Birthdate)) && error.ErrorCode == "PastValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(payload.Locale)) && error.ErrorCode == "LocaleValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(payload.TimeZone)) && error.ErrorCode == "TimeZoneValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(payload.Picture)) && error.ErrorCode == "UrlValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains("Key") && error.ErrorCode == "IdentifierValidator");
  }
}
