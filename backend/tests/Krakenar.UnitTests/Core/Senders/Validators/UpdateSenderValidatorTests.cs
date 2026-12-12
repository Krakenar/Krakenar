using FluentValidation.Results;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Senders.Settings;
using Krakenar.Core.Contacts;
using Krakenar.Core.Senders.Settings;

namespace Krakenar.Core.Senders.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateSenderValidatorTests
{
  private readonly UpdateSenderValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for an empty payload or valid fields at DisplayName MaximumLength.")]
  public void Given_ValidPayloads_When_Validate_Then_Valid()
  {
    UpdateSenderPayload empty = new();
    UpdateSenderPayload valid = new()
    {
      Email = new EmailPayload("support@example.com"),
      DisplayName = new Optional<string>(new string('a', DisplayName.MaximumLength)),
      Description = new Optional<string>("Updated description."),
      SendGrid = new SendGridSettingsDto("new-key")
    };

    Assert.True(_validator.Validate(empty).IsValid);
    Assert.True(_validator.Validate(valid).IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when DisplayName exceeds MaximumLength or nested values are invalid.")]
  public void Given_InvalidFields_When_Validate_Then_Invalid()
  {
    UpdateSenderPayload payload = new()
    {
      Email = new EmailPayload("invalid"),
      DisplayName = new Optional<string>(new string('a', DisplayName.MaximumLength + 1)),
      Twilio = new TwilioSettingsDto("", "")
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == "DisplayName.Value" && e.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == "Email.Address");
    Assert.Contains(result.Errors, e => e.PropertyName == "Twilio.AccountSid");
    Assert.Contains(result.Errors, e => e.PropertyName == "Twilio.AuthenticationToken");
  }

  [Fact(DisplayName = "Validate(Sender): it should reject mismatched kind or provider fields for an existing sender.")]
  public void Given_ExistingSender_When_ValidateMismatchedFields_Then_Invalid()
  {
    Sender sender = new(SenderId.NewId(null), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));
    UpdateSenderValidator validator = new(sender);

    UpdateSenderPayload matching = new()
    {
      Email = new EmailPayload("support@example.com"),
      SendGrid = new SendGridSettingsDto("new-key")
    };
    UpdateSenderPayload mismatched = new()
    {
      Phone = new PhonePayload("+15148454636", "CA"),
      Mailgun = new MailgunSettingsDto("mg-key", "mg.example.com")
    };

    Assert.True(validator.Validate(matching).IsValid);

    ValidationResult result = validator.Validate(mismatched);
    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateSenderPayload.Phone) && e.ErrorCode == "NullValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(UpdateSenderPayload.Mailgun) && e.ErrorCode == "NullValidator");
  }
}
