using FluentValidation.Results;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Messages;

namespace Krakenar.Core.Messages.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class RecipientValidatorTests
{
  private readonly RecipientValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for email, phone, and user recipients.")]
  public void Given_ValidRecipients_When_Validate_Then_Valid()
  {
    Assert.True(_validator.Validate(new RecipientPayload(new EmailPayload("ada@example.com"), "Ada Lovelace")).IsValid);
    Assert.True(_validator.Validate(new RecipientPayload(new PhonePayload("+15148454636", "CA"))).IsValid);
    Assert.True(_validator.Validate(new RecipientPayload("ada")).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when Type is not a defined RecipientType.")]
  public void Given_InvalidType_When_Validate_Then_Invalid()
  {
    RecipientPayload payload = new(new EmailPayload("ada@example.com")) { Type = (RecipientType)999 };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(RecipientPayload.Type) && e.ErrorCode == "EnumValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when Email address is invalid.")]
  public void Given_InvalidEmail_When_Validate_Then_Invalid()
  {
    RecipientPayload payload = new(new EmailPayload("aa@@bb..cc"));

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, e => e.PropertyName.Contains("Address") && e.ErrorCode == "EmailValidator");
  }

  [Fact(DisplayName = "Validate: it should enforce DisplayName maximum length when provided.")]
  public void Given_DisplayNameBoundaries_When_Validate_Then_BoundaryEnforced()
  {
    RecipientPayload atMax = new(new EmailPayload("ada@example.com"), new string('a', DisplayName.MaximumLength));
    RecipientPayload overMax = new(new EmailPayload("ada@example.com"), new string('a', DisplayName.MaximumLength + 1));

    Assert.True(_validator.Validate(atMax).IsValid);

    ValidationResult overResult = _validator.Validate(overMax);
    Assert.Contains(overResult.Errors, e => e.PropertyName == nameof(RecipientPayload.DisplayName) && e.ErrorCode == "MaximumLengthValidator");
  }
}
