using Krakenar.Contracts;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Senders.Settings;
using Krakenar.Core.Contacts;
using Krakenar.Core.Senders.Events;
using Krakenar.Core.Senders.Settings;

namespace Krakenar.Core.Senders;

[Trait(Traits.Category, Categories.Unit)]
public class SenderTests
{
  [Fact(DisplayName = "ctor(Email): it should create an email sender and raise EmailSenderCreated and settings changed.")]
  public void Given_ValidEmailArguments_When_Constructed_Then_EmailSenderCreated()
  {
    SenderId id = SenderId.NewId(realmId: null);
    Email email = new("no-reply@example.com");
    SendGridSettings settings = new("sg-api-key");
    DateTime createdOn = new(2026, 12, 11, 12, 0, 0, DateTimeKind.Utc);

    Sender sender = new(id, email, settings, isDefault: true, createdOn);

    Assert.Equal(id, sender.Id);
    Assert.Equal(SenderKind.Email, sender.Kind);
    Assert.True(sender.IsDefault);
    Assert.Equal(email, sender.Email);
    Assert.Equal(SenderProvider.SendGrid, sender.Provider);
    Assert.Equal(settings, sender.Settings);
    Assert.Null(sender.DisplayName);
    Assert.Null(sender.Description);
    Assert.False(sender.IsDeleted);
    Assert.Equal(2, sender.Version);
    Assert.Equal(createdOn, sender.CreatedOn);
    Assert.Equal(createdOn, sender.UpdatedOn);

    Assert.Collection(
      sender.Changes,
      e =>
      {
        EmailSenderCreated created = Assert.IsType<EmailSenderCreated>(e);
        Assert.True(created.IsDefault);
        Assert.Equal(email, created.Email);
        Assert.Equal(SenderProvider.SendGrid, created.Provider);
      },
      e =>
      {
        SenderSendGridSettingsChanged changed = Assert.IsType<SenderSendGridSettingsChanged>(e);
        Assert.Equal(settings, changed.Settings);
      });

    EntityKey key = sender.GetEntityKey();
    Assert.Equal(Sender.EntityType, key.Type);
    Assert.Equal(id.EntityId, key.Id);
    Assert.Equal(id.RealmId, key.RealmId);
  }

  [Fact(DisplayName = "ctor(Phone): it should create a phone sender and raise PhoneSenderCreated and settings changed.")]
  public void Given_ValidPhoneArguments_When_Constructed_Then_PhoneSenderCreated()
  {
    SenderId id = SenderId.NewId(realmId: null);
    Phone phone = new("+15148454636", "CA");
    TwilioSettings settings = new("AC123456", "auth-token");
    DateTime createdOn = new(2026, 12, 11, 12, 0, 0, DateTimeKind.Utc);

    Sender sender = new(id, phone, settings, isDefault: false, createdOn);

    Assert.Equal(id, sender.Id);
    Assert.Equal(SenderKind.Phone, sender.Kind);
    Assert.False(sender.IsDefault);
    Assert.Equal(phone, sender.Phone);
    Assert.Equal(SenderProvider.Twilio, sender.Provider);
    Assert.Equal(settings, sender.Settings);
    Assert.Equal(2, sender.Version);

    Assert.Collection(
      sender.Changes,
      e =>
      {
        PhoneSenderCreated created = Assert.IsType<PhoneSenderCreated>(e);
        Assert.False(created.IsDefault);
        Assert.Equal(phone, created.Phone);
        Assert.Equal(SenderProvider.Twilio, created.Provider);
      },
      e =>
      {
        SenderTwilioSettingsChanged changed = Assert.IsType<SenderTwilioSettingsChanged>(e);
        Assert.Equal(settings, changed.Settings);
      });
  }

  [Fact(DisplayName = "ctor(Email): it should throw ArgumentException when settings provider is incompatible.")]
  public void Given_IncompatibleEmailProvider_When_Constructed_Then_ArgumentException()
  {
    SenderId id = SenderId.NewId(null);
    Email email = new("no-reply@example.com");
    TwilioSettings settings = new("AC123", "token");

    ArgumentException exception = Assert.Throws<ArgumentException>(() => new Sender(id, email, settings));

    Assert.Equal("settings", exception.ParamName);
    Assert.Contains(SenderKind.Email.ToString(), exception.Message);
    Assert.Contains(SenderProvider.Twilio.ToString(), exception.Message);
  }

  [Theory(DisplayName = "ctor(Phone): it should throw ArgumentException when settings provider is incompatible.")]
  [InlineData(SenderProvider.Mailgun)]
  [InlineData(SenderProvider.SendGrid)]
  [InlineData(SenderProvider.SmtpProvider)]
  public void Given_IncompatiblePhoneProvider_When_Constructed_Then_ArgumentException(SenderProvider provider)
  {
    SenderId id = SenderId.NewId(null);
    Phone phone = new("+15148454636", "CA");
    SenderSettings settings = provider switch
    {
      SenderProvider.Mailgun => new MailgunSettings("mg-key", "mg.example.com"),
      SenderProvider.SendGrid => new SendGridSettings("sg-key"),
      SenderProvider.SmtpProvider => new SmtpProviderSettings("smtp.example.com", 587, SmtpSecurityMode.StartTls, "user", "pass"),
      _ => throw new InvalidOperationException()
    };

    ArgumentException exception = Assert.Throws<ArgumentException>(() => new Sender(id, phone, settings));

    Assert.Equal("settings", exception.ParamName);
    Assert.Contains(SenderKind.Phone.ToString(), exception.Message);
    Assert.Contains(provider.ToString(), exception.Message);
  }

  [Theory(DisplayName = "AreCompatible: it should return whether a SenderKind and SenderProvider are compatible.")]
  [InlineData(SenderKind.Email, SenderProvider.Mailgun, true)]
  [InlineData(SenderKind.Email, SenderProvider.SendGrid, true)]
  [InlineData(SenderKind.Email, SenderProvider.SmtpProvider, true)]
  [InlineData(SenderKind.Email, SenderProvider.Twilio, false)]
  [InlineData(SenderKind.Phone, SenderProvider.Twilio, true)]
  [InlineData(SenderKind.Phone, SenderProvider.Mailgun, false)]
  [InlineData(SenderKind.Phone, SenderProvider.SendGrid, false)]
  [InlineData(SenderKind.Phone, SenderProvider.SmtpProvider, false)]
  public void Given_KindAndProvider_When_AreCompatible_Then_ExpectedResult(SenderKind kind, SenderProvider provider, bool expected)
  {
    Assert.Equal(expected, Sender.AreCompatible(kind, provider));
  }

  [Fact(DisplayName = "AreCompatible: it should throw SenderProviderNotSupportedException for an unknown provider.")]
  public void Given_UnsupportedProvider_When_AreCompatible_Then_SenderProviderNotSupportedException()
  {
    SenderProvider invalid = (SenderProvider)(-1);

    SenderProviderNotSupportedException exception = Assert.Throws<SenderProviderNotSupportedException>(
      () => Sender.AreCompatible(SenderKind.Email, invalid));

    Assert.Equal(invalid, exception.Data["AttemptedProvider"]);
  }

  [Fact(DisplayName = "Delete: it should delete the sender once and ignore subsequent calls.")]
  public void Given_Sender_When_Delete_Then_DeletedOnce()
  {
    Sender sender = new(SenderId.NewId(null), new Email("no-reply@example.com"), new SendGridSettings("api-key"));
    sender.ClearChanges();
    long versionBefore = sender.Version;
    DateTime deletedOn = new(2026, 12, 11, 13, 0, 0, DateTimeKind.Utc);

    sender.Delete(deletedOn);
    Assert.True(sender.IsDeleted);
    Assert.Equal(versionBefore + 1, sender.Version);
    Assert.Equal(deletedOn, sender.UpdatedOn);
    Assert.IsType<SenderDeleted>(Assert.Single(sender.Changes));

    sender.ClearChanges();
    sender.Delete();
    Assert.True(sender.IsDeleted);
    Assert.Equal(versionBefore + 1, sender.Version);
    Assert.Empty(sender.Changes);
  }

  [Fact(DisplayName = "SetDefault: it should update IsDefault when changed and ignore when equal.")]
  public void Given_IsDefault_When_SetDefault_Then_UpdatedOnlyWhenDifferent()
  {
    Sender sender = new(SenderId.NewId(null), new Email("no-reply@example.com"), new SendGridSettings("api-key"), isDefault: false);
    sender.ClearChanges();
    long versionBefore = sender.Version;

    sender.SetDefault(false);
    Assert.Equal(versionBefore, sender.Version);
    Assert.Empty(sender.Changes);

    DateTime changedOn = new(2026, 12, 11, 14, 0, 0, DateTimeKind.Utc);
    sender.SetDefault(true, changedOn);

    Assert.True(sender.IsDefault);
    Assert.Equal(versionBefore + 1, sender.Version);
    Assert.Equal(changedOn, sender.UpdatedOn);
    SenderDefaultChanged @event = Assert.IsType<SenderDefaultChanged>(Assert.Single(sender.Changes));
    Assert.True(@event.IsDefault);
  }

  [Fact(DisplayName = "SetEmail: it should update Email when changed and ignore when equal.")]
  public void Given_EmailSender_When_SetEmail_Then_UpdatedOnlyWhenDifferent()
  {
    Email initial = new("no-reply@example.com");
    Sender sender = new(SenderId.NewId(null), initial, new SendGridSettings("api-key"));
    sender.ClearChanges();
    long versionBefore = sender.Version;

    sender.SetEmail(new Email("no-reply@example.com"));
    Assert.Equal(versionBefore, sender.Version);
    Assert.Empty(sender.Changes);

    Email next = new("support@example.com");
    DateTime changedOn = new(2026, 12, 11, 15, 0, 0, DateTimeKind.Utc);
    sender.SetEmail(next, changedOn);

    Assert.Equal(next, sender.Email);
    Assert.Equal(versionBefore + 1, sender.Version);
    Assert.Equal(changedOn, sender.UpdatedOn);
    SenderEmailChanged @event = Assert.IsType<SenderEmailChanged>(Assert.Single(sender.Changes));
    Assert.Equal(next, @event.Email);
  }

  [Fact(DisplayName = "SetPhone: it should update Phone when changed and ignore when equal.")]
  public void Given_PhoneSender_When_SetPhone_Then_UpdatedOnlyWhenDifferent()
  {
    Phone initial = new("+15148454636", "CA");
    Sender sender = new(SenderId.NewId(null), initial, new TwilioSettings("AC123", "token"));
    sender.ClearChanges();
    long versionBefore = sender.Version;

    sender.SetPhone(new Phone("+15148454636", "CA"));
    Assert.Equal(versionBefore, sender.Version);
    Assert.Empty(sender.Changes);

    Phone next = new("+14185551234", "CA");
    DateTime changedOn = new(2026, 12, 11, 15, 30, 0, DateTimeKind.Utc);
    sender.SetPhone(next, changedOn);

    Assert.Equal(next, sender.Phone);
    Assert.Equal(versionBefore + 1, sender.Version);
    Assert.Equal(changedOn, sender.UpdatedOn);
    SenderPhoneChanged @event = Assert.IsType<SenderPhoneChanged>(Assert.Single(sender.Changes));
    Assert.Equal(next, @event.Phone);
  }

  [Fact(DisplayName = "SetSettings: it should update settings when changed and ignore when equal.")]
  public void Given_Settings_When_SetSettings_Then_UpdatedOnlyWhenDifferent()
  {
    SmtpProviderSettings initial = new("smtp.example.com", 587, SmtpSecurityMode.StartTls, "user", "pass");
    Sender sender = new(SenderId.NewId(null), new Email("no-reply@example.com"), initial);
    sender.ClearChanges();
    long versionBefore = sender.Version;

    sender.SetSettings(new SmtpProviderSettings("smtp.example.com", 587, SmtpSecurityMode.StartTls, "user", "pass"));
    Assert.Equal(versionBefore, sender.Version);
    Assert.Empty(sender.Changes);

    SmtpProviderSettings next = new("smtp.example.org", 465, SmtpSecurityMode.SslOnConnect, "user2", "pass2");
    DateTime changedOn = new(2026, 12, 11, 16, 0, 0, DateTimeKind.Utc);
    sender.SetSettings(next, changedOn);

    Assert.Equal(next, sender.Settings);
    Assert.Equal(versionBefore + 1, sender.Version);
    Assert.Equal(changedOn, sender.UpdatedOn);
    SenderSmtpProviderSettingsChanged @event = Assert.IsType<SenderSmtpProviderSettingsChanged>(Assert.Single(sender.Changes));
    Assert.Equal(next, @event.Settings);
  }

  [Fact(DisplayName = "Update: it should update DisplayName and Description, clear optional fields, and ignore no-op updates.")]
  public void Given_Updates_When_Update_Then_StateAndEventsReflectChanges()
  {
    Sender sender = new(SenderId.NewId(null), new Email("no-reply@example.com"), new MailgunSettings("api-key", "example.com"));
    sender.ClearChanges();
    long versionBefore = sender.Version;

    DisplayName displayName = new("Support");
    Description description = new("Transactional emails.");
    DateTime updatedOn = new(2026, 12, 11, 17, 0, 0, DateTimeKind.Utc);

    sender.Update(new Optional<DisplayName>(displayName), new Optional<Description>(description), updatedOn);

    Assert.Equal(displayName, sender.DisplayName);
    Assert.Equal(description, sender.Description);
    Assert.Equal(versionBefore + 1, sender.Version);
    Assert.Equal(updatedOn, sender.UpdatedOn);
    Assert.IsType<SenderUpdated>(Assert.Single(sender.Changes));

    // No-op update with identical values
    sender.ClearChanges();
    sender.Update(new Optional<DisplayName>(displayName), new Optional<Description>(description));
    Assert.Equal(versionBefore + 1, sender.Version);
    Assert.Empty(sender.Changes);

    // Update Description only while DisplayName is omitted (null)
    Description updatedDescription = new("Updated description.");
    sender.Update(displayName: null, new Optional<Description>(updatedDescription));
    Assert.Equal(displayName, sender.DisplayName);
    Assert.Equal(updatedDescription, sender.Description);
    Assert.Equal(versionBefore + 2, sender.Version);
    Assert.IsType<SenderUpdated>(Assert.Single(sender.Changes));

    // Clear optional fields
    sender.ClearChanges();
    sender.Update(new Optional<DisplayName>(null), new Optional<Description>(null));
    Assert.Null(sender.DisplayName);
    Assert.Null(sender.Description);
    Assert.Equal(versionBefore + 3, sender.Version);
    Assert.IsType<SenderUpdated>(Assert.Single(sender.Changes));
  }

  [Fact(DisplayName = "ToString: it should format Email and Phone senders with and without DisplayName.")]
  public void Given_Senders_When_ToString_Then_Formatted()
  {
    Sender emailSender = new(SenderId.NewId(null), new Email("no-reply@example.com"), new SendGridSettings("api-key"));
    Assert.Equal("no-reply@example.com", emailSender.ToString());

    emailSender.Update(new Optional<DisplayName>(new DisplayName("Acme")), description: null);
    Assert.Equal("Acme <no-reply@example.com>", emailSender.ToString());

    Sender phoneSender = new(SenderId.NewId(null), new Phone("+15148454636", "CA"), new TwilioSettings("AC123", "token"));
    Assert.Equal("+15148454636", phoneSender.ToString());

    phoneSender.Update(new Optional<DisplayName>(new DisplayName("Acme SMS")), description: null);
    Assert.Equal("Acme SMS <+15148454636>", phoneSender.ToString());
  }

  [Fact(DisplayName = "Email: it should throw InvalidOperationException when accessed on a phone sender.")]
  public void Given_PhoneSender_When_GetEmail_Then_InvalidOperationException()
  {
    Sender sender = new(SenderId.NewId(null), new Phone("+15148454636", "CA"), new TwilioSettings("AC123", "token"));

    Assert.Throws<InvalidOperationException>(() => _ = sender.Email);
  }

  [Fact(DisplayName = "Phone: it should throw InvalidOperationException when accessed on an email sender.")]
  public void Given_EmailSender_When_GetPhone_Then_InvalidOperationException()
  {
    Sender sender = new(SenderId.NewId(null), new Email("no-reply@example.com"), new SendGridSettings("api-key"));

    Assert.Throws<InvalidOperationException>(() => _ = sender.Phone);
  }

  [Fact(DisplayName = "SetEmail: it should throw InvalidOperationException when called on a phone sender.")]
  public void Given_PhoneSender_When_SetEmail_Then_InvalidOperationException()
  {
    Sender sender = new(SenderId.NewId(null), new Phone("+15148454636", "CA"), new TwilioSettings("AC123", "token"));

    Assert.Throws<InvalidOperationException>(() => sender.SetEmail(new Email("no-reply@example.com")));
  }

  [Fact(DisplayName = "SetPhone: it should throw InvalidOperationException when called on an email sender.")]
  public void Given_EmailSender_When_SetPhone_Then_InvalidOperationException()
  {
    Sender sender = new(SenderId.NewId(null), new Email("no-reply@example.com"), new SendGridSettings("api-key"));

    Assert.Throws<InvalidOperationException>(() => sender.SetPhone(new Phone("+15148454636", "CA")));
  }

  [Fact(DisplayName = "SetSettings: it should throw ArgumentException when the settings provider does not match.")]
  public void Given_MismatchedProvider_When_SetSettings_Then_ArgumentException()
  {
    Sender sender = new(SenderId.NewId(null), new Email("no-reply@example.com"), new SendGridSettings("api-key"));

    ArgumentException exception = Assert.Throws<ArgumentException>(
      () => sender.SetSettings(new MailgunSettings("mg-key", "mg.example.com")));

    Assert.Equal("settings", exception.ParamName);
  }
}
