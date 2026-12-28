using FluentValidation.Results;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Senders.Settings;
using Krakenar.Core.Contacts;
using Krakenar.Core.Senders.Settings;

namespace Krakenar.Core.Senders.Validators;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceSenderValidatorTests
{
  private readonly CreateOrReplaceSenderValidator _validator = new();

  [Fact(DisplayName = "Validate: it should succeed for a valid email sender payload at DisplayName MaximumLength.")]
  public void Given_ValidEmailPayloadAtMaxLength_When_Validate_Then_Valid()
  {
    CreateOrReplaceSenderPayload payload = new()
    {
      Email = new EmailPayload("no-reply@example.com"),
      DisplayName = new string('a', DisplayName.MaximumLength),
      Description = "Transactional email sender.",
      SendGrid = new SendGridSettingsDto("sg-api-key")
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should succeed for a valid phone sender payload.")]
  public void Given_ValidPhonePayload_When_Validate_Then_Valid()
  {
    CreateOrReplaceSenderPayload payload = new()
    {
      Phone = new PhonePayload("+15148454636", "CA"),
      Twilio = new TwilioSettingsDto("AC123", "token")
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.True(result.IsValid);
  }

  [Theory(DisplayName = "Validate: it should succeed for every compatible email provider.")]
  [InlineData(SenderProvider.Mailgun)]
  [InlineData(SenderProvider.SendGrid)]
  [InlineData(SenderProvider.SmtpProvider)]
  public void Given_CompatibleEmailProvider_When_Validate_Then_Valid(SenderProvider provider)
  {
    CreateOrReplaceSenderPayload payload = new()
    {
      Email = new EmailPayload("no-reply@example.com")
    };
    switch (provider)
    {
      case SenderProvider.Mailgun:
        payload.Mailgun = new MailgunSettingsDto("mg-key", "mg.example.com");
        break;
      case SenderProvider.SendGrid:
        payload.SendGrid = new SendGridSettingsDto("sg-key");
        break;
      case SenderProvider.SmtpProvider:
        payload.SmtpProvider = new SmtpProviderSettingsDto("smtp.example.com", 587, SmtpSecurityMode.StartTls, "user", "pass");
        break;
    }

    ValidationResult result = _validator.Validate(payload);

    Assert.True(result.IsValid);
  }

  [Fact(DisplayName = "Validate: it should fail when neither Email nor Phone is specified, or when both are specified.")]
  public void Given_InvalidKindCount_When_Validate_Then_SenderKindValidatorError()
  {
    CreateOrReplaceSenderPayload neither = new() { SendGrid = new SendGridSettingsDto("sg-key") };
    CreateOrReplaceSenderPayload both = new()
    {
      Email = new EmailPayload("no-reply@example.com"),
      Phone = new PhonePayload("+15148454636", "CA"),
      SendGrid = new SendGridSettingsDto("sg-key")
    };

    ValidationResult neitherResult = _validator.Validate(neither);
    ValidationResult bothResult = _validator.Validate(both);

    Assert.False(neitherResult.IsValid);
    Assert.Contains(neitherResult.Errors, e => e.ErrorCode == "SenderKindValidator");
    Assert.False(bothResult.IsValid);
    Assert.Contains(bothResult.Errors, e => e.ErrorCode == "SenderKindValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when zero or multiple providers are specified.")]
  public void Given_InvalidProviderCount_When_Validate_Then_SenderProviderValidatorError()
  {
    CreateOrReplaceSenderPayload none = new() { Email = new EmailPayload("no-reply@example.com") };
    CreateOrReplaceSenderPayload multiple = new()
    {
      Email = new EmailPayload("no-reply@example.com"),
      SendGrid = new SendGridSettingsDto("sg-key"),
      Mailgun = new MailgunSettingsDto("mg-key", "mg.example.com")
    };

    ValidationResult noneResult = _validator.Validate(none);
    ValidationResult multipleResult = _validator.Validate(multiple);

    Assert.False(noneResult.IsValid);
    Assert.Contains(noneResult.Errors, e => e.ErrorCode == "SenderProviderValidator");
    Assert.False(multipleResult.IsValid);
    Assert.Contains(multipleResult.Errors, e => e.ErrorCode == "SenderProviderValidator");
  }

  [Fact(DisplayName = "Validate: it should fail with SenderValidator when Email is paired with Twilio.")]
  public void Given_EmailWithTwilio_When_Validate_Then_SenderValidatorError()
  {
    CreateOrReplaceSenderPayload payload = new()
    {
      Email = new EmailPayload("no-reply@example.com"),
      Twilio = new TwilioSettingsDto("AC123", "token")
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.ErrorCode == "SenderValidator");
    Assert.DoesNotContain(result.Errors, e => e.ErrorCode == "SenderKindValidator");
    Assert.DoesNotContain(result.Errors, e => e.ErrorCode == "SenderProviderValidator");
  }

  [Theory(DisplayName = "Validate: it should fail with SenderValidator when Phone is paired with an email provider.")]
  [InlineData(SenderProvider.Mailgun)]
  [InlineData(SenderProvider.SendGrid)]
  [InlineData(SenderProvider.SmtpProvider)]
  public void Given_PhoneWithEmailProvider_When_Validate_Then_SenderValidatorError(SenderProvider provider)
  {
    CreateOrReplaceSenderPayload payload = new()
    {
      Phone = new PhonePayload("+15148454636", "CA")
    };
    switch (provider)
    {
      case SenderProvider.Mailgun:
        payload.Mailgun = new MailgunSettingsDto("mg-key", "mg.example.com");
        break;
      case SenderProvider.SendGrid:
        payload.SendGrid = new SendGridSettingsDto("sg-key");
        break;
      case SenderProvider.SmtpProvider:
        payload.SmtpProvider = new SmtpProviderSettingsDto("smtp.example.com", 587, SmtpSecurityMode.StartTls, "user", "pass");
        break;
    }

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.ErrorCode == "SenderValidator");
    Assert.DoesNotContain(result.Errors, e => e.ErrorCode == "SenderKindValidator");
    Assert.DoesNotContain(result.Errors, e => e.ErrorCode == "SenderProviderValidator");
  }

  [Fact(DisplayName = "Validate: it should fail when DisplayName exceeds MaximumLength or nested settings are invalid.")]
  public void Given_OverMaxDisplayNameAndInvalidSettings_When_Validate_Then_Invalid()
  {
    CreateOrReplaceSenderPayload payload = new()
    {
      Email = new EmailPayload("not-an-email"),
      DisplayName = new string('a', DisplayName.MaximumLength + 1),
      Mailgun = new MailgunSettingsDto("", "")
    };

    ValidationResult result = _validator.Validate(payload);

    Assert.False(result.IsValid);
    Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateOrReplaceSenderPayload.DisplayName) && e.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(result.Errors, e => e.PropertyName == "Email.Address");
    Assert.Contains(result.Errors, e => e.PropertyName == "Mailgun.ApiKey");
    Assert.Contains(result.Errors, e => e.PropertyName == "Mailgun.DomainName");
  }

  [Fact(DisplayName = "Validate: it should fail when nested provider secrets exceed their maximum lengths.")]
  public void Given_ProviderSecretsTooLong_When_Validate_Then_MaximumLengthValidator()
  {
    CreateOrReplaceSenderPayload sendGrid = new()
    {
      Email = new EmailPayload("no-reply@example.com"),
      SendGrid = new SendGridSettingsDto(new string('a', byte.MaxValue + 1))
    };
    CreateOrReplaceSenderPayload smtp = new()
    {
      Email = new EmailPayload("no-reply@example.com"),
      SmtpProvider = new SmtpProviderSettingsDto("smtp.example.com", 587, SmtpSecurityMode.StartTls, "user", new string('p', 1025))
    };

    Assert.Contains(_validator.Validate(sendGrid).Errors, e => e.PropertyName == "SendGrid.ApiKey" && e.ErrorCode == "MaximumLengthValidator");
    Assert.Contains(_validator.Validate(smtp).Errors, e => e.PropertyName == "SmtpProvider.Password" && e.ErrorCode == "MaximumLengthValidator");
  }

  [Fact(DisplayName = "Validate(Sender): it should require matching kind and provider when replacing an existing sender.")]
  public void Given_ExistingSender_When_ValidateWithMismatchedKindOrProvider_Then_Invalid()
  {
    Sender sender = new(SenderId.NewId(null), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));
    CreateOrReplaceSenderValidator validator = new(sender);

    CreateOrReplaceSenderPayload matching = new()
    {
      Email = new EmailPayload("support@example.com"),
      SendGrid = new SendGridSettingsDto("new-key")
    };
    CreateOrReplaceSenderPayload mismatched = new()
    {
      Phone = new PhonePayload("+15148454636", "CA"),
      Mailgun = new MailgunSettingsDto("mg-key", "mg.example.com")
    };

    Assert.True(validator.Validate(matching).IsValid);

    ValidationResult mismatchedResult = validator.Validate(mismatched);
    Assert.False(mismatchedResult.IsValid);
    Assert.Contains(mismatchedResult.Errors, e => e.PropertyName == nameof(CreateOrReplaceSenderPayload.Email) && e.ErrorCode == "NotNullValidator");
    Assert.Contains(mismatchedResult.Errors, e => e.PropertyName == nameof(CreateOrReplaceSenderPayload.Phone) && e.ErrorCode == "NullValidator");
    Assert.Contains(mismatchedResult.Errors, e => e.PropertyName == nameof(CreateOrReplaceSenderPayload.SendGrid) && e.ErrorCode == "NotNullValidator");
  }
}
