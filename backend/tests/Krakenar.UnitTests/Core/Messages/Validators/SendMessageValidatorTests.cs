using FluentValidation.Results;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Messages;

namespace Krakenar.Core.Messages.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class SendMessageValidatorTests
{
  private readonly SendMessageValidator _validator = new();

  [Theory(DisplayName = "Validate: it should succeed when Sender is a Guid or a defined SenderKind.")]
  [InlineData("00000000-0000-0000-0000-000000000001")]
  [InlineData("Email")]
  [InlineData("email")]
  [InlineData("Phone")]
  public void Given_ValidSender_When_Validate_Then_Valid(string sender)
  {
    SendMessagePayload payload = CreateValidPayload(sender);

    Assert.True(_validator.Validate(payload).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when Sender is empty or not a Guid/SenderKind.")]
  public void Given_InvalidSender_When_Validate_Then_Invalid()
  {
    ValidationResult empty = _validator.Validate(CreateValidPayload("") with { Sender = "" });
    ValidationResult unknown = _validator.Validate(CreateValidPayload("Smtp"));

    Assert.Contains(empty.Errors, e => e.PropertyName == nameof(SendMessagePayload.Sender) && e.ErrorCode == "NotEmptyValidator");
    Assert.Contains(unknown.Errors, e => e.PropertyName == nameof(SendMessagePayload.Sender) && e.ErrorCode == "SenderValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when Template is empty.")]
  public void Given_EmptyTemplate_When_Validate_Then_Invalid()
  {
    ValidationResult result = _validator.Validate(CreateValidPayload() with { Template = " " });

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SendMessagePayload.Template) && e.ErrorCode == "NotEmptyValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when no To recipient is present.")]
  public void Given_NoToRecipient_When_Validate_Then_Invalid()
  {
    SendMessagePayload payload = CreateValidPayload() with
    {
      Recipients = [new RecipientPayload(new EmailPayload("ada@example.com"), type: RecipientType.CC)]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SendMessagePayload.Recipients) && e.ErrorCode == "RecipientsValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when Locale is invalid and ignore null/whitespace Locale.")]
  public void Given_Locale_When_Validate_Then_BoundaryEnforced()
  {
    Assert.True(_validator.Validate(CreateValidPayload() with { Locale = null }).IsValid);
    Assert.True(_validator.Validate(CreateValidPayload() with { Locale = "   " }).IsValid);

    ValidationResult invalid = _validator.Validate(CreateValidPayload() with { Locale = "not-a-locale" });
    Assert.Contains(invalid.Errors, e => e.PropertyName == nameof(SendMessagePayload.Locale) && e.ErrorCode == "LocaleValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when a variable key is not an identifier.")]
  public void Given_InvalidVariableKey_When_Validate_Then_Invalid()
  {
    SendMessagePayload payload = CreateValidPayload() with
    {
      Variables = new() { ["1invalid"] = "value" }
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, e => e.PropertyName.Contains("Key") && e.ErrorCode == "IdentifierValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when Recipients is empty.")]
  public void Given_EmptyRecipients_When_Validate_Then_Invalid()
  {
    SendMessagePayload payload = CreateValidPayload() with { Recipients = [] };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, e => e.PropertyName == nameof(SendMessagePayload.Recipients) && e.ErrorCode == "RecipientsValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when a recipient email is invalid.")]
  public void Given_InvalidRecipientEmail_When_Validate_Then_Invalid()
  {
    SendMessagePayload payload = CreateValidPayload() with
    {
      Recipients = [new RecipientPayload(new EmailPayload("aa@@bb..cc"))]
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, e => e.PropertyName.Contains("Address") && e.ErrorCode == "EmailValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when a variable value is empty.")]
  public void Given_EmptyVariableValue_When_Validate_Then_Invalid()
  {
    SendMessagePayload payload = CreateValidPayload() with
    {
      Variables = new() { ["first_name"] = "" }
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.Contains(result.Errors, e => e.PropertyName.Contains("Value") && e.ErrorCode == "NotEmptyValidator");
  }

  private static SendMessagePayload CreateValidPayload(string sender = "Email")
    => new(sender, "Welcome")
    {
      Locale = "fr-CA",
      Variables = { ["first_name"] = "Ada" },
      Recipients = [new RecipientPayload(new EmailPayload("ada@example.com"))]
    };
}
