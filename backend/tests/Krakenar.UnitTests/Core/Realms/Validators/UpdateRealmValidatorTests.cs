using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Settings;

namespace Krakenar.Core.Realms.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateRealmValidatorTests
{
  private readonly UpdateRealmValidator _validator = new();

  [Fact(DisplayName = "It should accept a payload whose optional fields are absent or white space.")]
  public void Given_EmptyPayload_When_Validate_Then_Valid()
  {
    UpdateRealmPayload payload = new()
    {
      UniqueSlug = "   ",
      DisplayName = new Optional<string>(null),
      Description = new Optional<string>("   "),
      Url = new Optional<string>("   ")
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should accept a present profile.")]
  public void Given_Profile_When_Validate_Then_Valid()
  {
    UpdateRealmPayload payload = new()
    {
      UniqueSlug = "acme-corp",
      DisplayName = new Optional<string>("Acme"),
      Description = new Optional<string>("The Acme realm."),
      Url = new Optional<string>("https://acme.example.com"),
      UniqueNameSettings = new UniqueNameSettingsDto("abcXYZ"),
      PasswordSettings = new PasswordSettingsDto(),
      RequireUniqueEmail = true,
      RequireConfirmedAccount = false,
      CustomAttributes = [new CustomAttributeDto("tier", "gold")]
    };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject a present value that breaks the same rules as create or replace.")]
  public void Given_InvalidProfile_When_Validate_Then_Errors()
  {
    UpdateRealmPayload payload = new()
    {
      UniqueSlug = "Bad Slug!",
      DisplayName = new Optional<string>(new string('a', DisplayName.MaximumLength + 1)),
      Url = new Optional<string>("not-a-url"),
      UniqueNameSettings = new UniqueNameSettingsDto(string.Empty),
      PasswordSettings = new PasswordSettingsDto(1, 8, true, true, true, true, string.Empty),
      CustomAttributes = [new CustomAttributeDto("1key", "value")]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, error => error.PropertyName == nameof(payload.UniqueSlug));
    Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(payload.DisplayName)) && error.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(payload.Url)));
    Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(payload.UniqueNameSettings)));
    Assert.Contains(result.Errors, error => error.PropertyName.Contains(nameof(payload.PasswordSettings)));
    Assert.Contains(result.Errors, error => error.PropertyName.Contains("Key") && error.ErrorCode == "IdentifierValidator");
  }
}
