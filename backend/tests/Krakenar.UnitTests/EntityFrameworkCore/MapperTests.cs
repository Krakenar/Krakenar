using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Senders.Settings;
using Krakenar.Core.Contacts;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Events;
using Krakenar.Core.Senders.Settings;
using Krakenar.EntityFrameworkCore.Entities;

namespace Krakenar.EntityFrameworkCore;

[Trait(Traits.Category, Categories.Unit)]
public class MapperTests
{
  private const string EncryptedSecret = "encrypted-sender-secret";

  [Fact(DisplayName = "ToSender: it should redact the Mailgun API key.")]
  public void Given_MailgunSender_When_ToSender_Then_ApiKeyRedacted()
  {
    SenderEntity source = CreateEmailSender(SenderProvider.Mailgun);
    source.Apply(CreateEvent(new SenderMailgunSettingsChanged(new MailgunSettings(EncryptedSecret, "mg.example.com"))));

    SenderDto dto = new Mapper().ToSender(source);

    Assert.NotNull(dto.Mailgun);
    Assert.Equal("mg.example.com", dto.Mailgun.DomainName);
    Assert.Equal("<REDACTED>", dto.Mailgun.ApiKey);
    Assert.DoesNotContain(EncryptedSecret, JsonSerializer.Serialize(dto));
  }

  [Fact(DisplayName = "ToSender: it should redact the SendGrid API key.")]
  public void Given_SendGridSender_When_ToSender_Then_ApiKeyRedacted()
  {
    SenderEntity source = CreateEmailSender(SenderProvider.SendGrid);
    source.Apply(CreateEvent(new SenderSendGridSettingsChanged(new SendGridSettings(EncryptedSecret))));

    SenderDto dto = new Mapper().ToSender(source);

    Assert.NotNull(dto.SendGrid);
    Assert.Equal("<REDACTED>", dto.SendGrid.ApiKey);
    Assert.DoesNotContain(EncryptedSecret, JsonSerializer.Serialize(dto));
  }

  [Fact(DisplayName = "ToSender: it should redact the SMTP password.")]
  public void Given_SmtpSender_When_ToSender_Then_PasswordRedacted()
  {
    SenderEntity source = CreateEmailSender(SenderProvider.SmtpProvider);
    source.Apply(CreateEvent(new SenderSmtpProviderSettingsChanged(new SmtpProviderSettings("smtp.example.com", 587, SmtpSecurityMode.StartTls, "mailer", EncryptedSecret))));

    SenderDto dto = new Mapper().ToSender(source);

    Assert.NotNull(dto.SmtpProvider);
    Assert.Equal("smtp.example.com", dto.SmtpProvider.Host);
    Assert.Equal((ushort)587, dto.SmtpProvider.Port);
    Assert.Equal(SmtpSecurityMode.StartTls, dto.SmtpProvider.Security);
    Assert.Equal("mailer", dto.SmtpProvider.Username);
    Assert.Equal("<REDACTED>", dto.SmtpProvider.Password);
    Assert.DoesNotContain(EncryptedSecret, JsonSerializer.Serialize(dto));
  }

  [Fact(DisplayName = "ToSender: it should redact the Twilio authentication token.")]
  public void Given_TwilioSender_When_ToSender_Then_AuthenticationTokenRedacted()
  {
    SenderEntity source = CreatePhoneSender();
    source.Apply(CreateEvent(new SenderTwilioSettingsChanged(new TwilioSettings("AC123", EncryptedSecret))));

    SenderDto dto = new Mapper().ToSender(source);

    Assert.NotNull(dto.Twilio);
    Assert.Equal("AC123", dto.Twilio.AccountSid);
    Assert.Equal("<REDACTED>", dto.Twilio.AuthenticationToken);
    Assert.DoesNotContain(EncryptedSecret, JsonSerializer.Serialize(dto));
  }

  private static SenderEntity CreateEmailSender(SenderProvider provider)
  {
    SenderId senderId = SenderId.NewId(realmId: null);
    return new SenderEntity(senderId, realmId: null, CreateEvent(new EmailSenderCreated(IsDefault: true, new Email("noreply@example.com"), provider)));
  }

  private static SenderEntity CreatePhoneSender()
  {
    SenderId senderId = SenderId.NewId(realmId: null);
    return new SenderEntity(senderId, realmId: null, CreateEvent(new PhoneSenderCreated(IsDefault: true, new Phone("+15145550100", "CA"), SenderProvider.Twilio)));
  }

  private static T CreateEvent<T>(T @event) where T : Krakenar.Core.DomainEvent
  {
    @event.Version = @event is EmailSenderCreated or PhoneSenderCreated ? 1 : 2;
    @event.OccurredOn = DateTime.UtcNow;
    return @event;
  }
}
