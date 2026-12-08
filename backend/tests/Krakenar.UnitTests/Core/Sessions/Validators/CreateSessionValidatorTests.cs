using Bogus;
using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Sessions;

namespace Krakenar.Core.Sessions.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class CreateSessionValidatorTests
{
  private readonly Faker _faker = new();
  private readonly CreateSessionValidator _validator = new();

  [Fact(DisplayName = "It should accept a payload with a user identifier.")]
  public void Given_ValidPayload_When_Validate_Then_Valid()
  {
    CreateSessionPayload payload = new(_faker.Internet.UserName(), isPersistent: true, [new CustomAttributeDto(Key(), _faker.Lorem.Word())]);

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "It should reject an empty user.")]
  public void Given_EmptyUser_When_Validate_Then_NotEmptyValidator()
  {
    CreateSessionPayload payload = new(string.Empty);

    FluentValidation.ValidationException exception = Assert.Throws<FluentValidation.ValidationException>(() => _validator.ValidateAndThrow(payload));

    Assert.Contains(exception.Errors, error => error.ErrorCode == "NotEmptyValidator" && error.PropertyName == "User");
  }

  [Fact(DisplayName = "It should reject whitespace-only user.")]
  public void Given_WhitespaceUser_When_Validate_Then_NotEmptyValidator()
  {
    CreateSessionPayload payload = new("   ");

    Assert.Contains(_validator.Validate(payload).Errors, error => error.ErrorCode == "NotEmptyValidator" && error.PropertyName == "User");
  }

  [Fact(DisplayName = "It should reject invalid custom attributes.")]
  public void Given_InvalidCustomAttribute_When_Validate_Then_Invalid()
  {
    CreateSessionPayload payload = new(_faker.Internet.UserName())
    {
      CustomAttributes = [new CustomAttributeDto(string.Empty, _faker.Lorem.Word())]
    };

    Assert.Contains(_validator.Validate(payload).Errors, error => error.PropertyName.StartsWith("CustomAttributes"));
  }

  [Fact(DisplayName = "It should accept an empty custom attribute list.")]
  public void Given_EmptyCustomAttributes_When_Validate_Then_Valid()
  {
    CreateSessionPayload payload = new(_faker.Internet.UserName()) { CustomAttributes = [] };

    Assert.True(_validator.Validate(payload).IsValid);
  }

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
}
