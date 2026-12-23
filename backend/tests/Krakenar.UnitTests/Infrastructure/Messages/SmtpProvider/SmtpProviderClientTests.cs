using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Senders.Settings;
using Krakenar.Core;
using Krakenar.Core.Contacts;
using Krakenar.Core.Encryption;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MimeKit;
using Moq;

namespace Krakenar.Infrastructure.Messages.SmtpProvider;

[Trait(Traits.Category, Categories.Unit)]
public class SmtpProviderClientTests : IDisposable
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly UniqueNameSettings _uniqueNameSettings = new();
  private readonly Locale _locale = new("en");

  private readonly Mock<IEncryptionManager> _encryptionManager = new();
  private readonly ServiceProvider _serviceProvider;
  private readonly IMessageClient _client;

  public SmtpProviderClientTests()
  {
    _encryptionManager.Setup(x => x.Decrypt(It.IsAny<string>())).Returns((string value) => value.StartsWith("enc:") ? value["enc:".Length..] : value);

    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Encryption:Key"] = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA="
      })
      .Build();

    ServiceCollection services = new();
    services.AddSingleton(configuration);
    services.AddLogging();
    services.AddKrakenarInfrastructure();
    services.AddSingleton(_encryptionManager.Object);
    _serviceProvider = services.BuildServiceProvider();
    _client = _serviceProvider.GetRequiredKeyedService<IMessageClient>(SenderProvider.SmtpProvider);
  }

  public void Dispose()
  {
    _serviceProvider.Dispose();
  }

  [Fact(DisplayName = "SendAsync: it should authenticate, send a decrypted MIME message, and return SMTP result data.")]
  public async Task Given_SuccessfulDelivery_When_SendAsync_Then_MimeSentAndDataReturned()
  {
    await using SmtpTestServer server = SmtpTestServer.Start();
    Sender sender = CreateEmailSender(server, displayName: "Krakenar");
    Message message = CreateMessage(
      sender,
      subject: "Welcome",
      body: TemplateContent.PlainText("enc:Hello Ada"),
      recipients:
      [
        new Recipient(RecipientType.To, new Email("ada@example.com"), displayName: new DisplayName("Ada")),
        new Recipient(RecipientType.CC, new Email("grace@example.com"), displayName: new DisplayName("Grace")),
        new Recipient(RecipientType.Bcc, new Email("alan@example.com"))
      ]);

    IReadOnlyDictionary<string, string> data = await _client.SendAsync(message, sender, _cancellationToken);
    await server.WaitForMessageAsync(_cancellationToken);

    Assert.Equal("2.0.0 OK", data["Response"]);
    Assert.Equal("3", data["AcceptedRecipients"]);
    Assert.Equal("0", data["RejectedRecipients"]);

    Assert.True(server.Authenticated);
    Assert.Equal("mailer", server.Username);
    Assert.Equal("smtp-pass", server.Password);
    Assert.Equal("no-reply@example.com", server.MailFrom);
    Assert.Equal(["ada@example.com", "grace@example.com", "alan@example.com"], server.Recipients);

    MimeMessage mime = await ParseAsync(server.Data!);
    MailboxAddress from = Assert.IsType<MailboxAddress>(Assert.Single(mime.From));
    Assert.Equal("Krakenar", from.Name);
    Assert.Equal("no-reply@example.com", from.Address);
    Assert.Equal("Welcome", mime.Subject);
    Assert.Equal("Hello Ada", mime.TextBody?.TrimEnd());
    Assert.Null(mime.HtmlBody);

    MailboxAddress to = Assert.IsType<MailboxAddress>(Assert.Single(mime.To));
    Assert.Equal("Ada", to.Name);
    Assert.Equal("ada@example.com", to.Address);
    MailboxAddress cc = Assert.IsType<MailboxAddress>(Assert.Single(mime.Cc));
    Assert.Equal("Grace", cc.Name);
    Assert.Equal("grace@example.com", cc.Address);
    Assert.Empty(mime.Bcc);

    _encryptionManager.Verify(x => x.Decrypt("enc:Hello Ada"), Times.Once);
    _encryptionManager.Verify(x => x.Decrypt("enc:smtp-pass"), Times.Once);
  }

  [Fact(DisplayName = "SendAsync: it should send HTML content as the HTML body.")]
  public async Task Given_HtmlBody_When_SendAsync_Then_HtmlBodySent()
  {
    await using SmtpTestServer server = SmtpTestServer.Start();
    Sender sender = CreateEmailSender(server);
    Message message = CreateMessage(sender, body: TemplateContent.Html("enc:<p>Hello</p>"));

    await _client.SendAsync(message, sender, _cancellationToken);
    await server.WaitForMessageAsync(_cancellationToken);

    MimeMessage mime = await ParseAsync(server.Data!);
    Assert.Equal("<p>Hello</p>", mime.HtmlBody?.TrimEnd());
    Assert.Null(mime.TextBody);
  }

  [Fact(DisplayName = "SendAsync: it should omit subject when the message has no subject.")]
  public async Task Given_NoSubject_When_SendAsync_Then_SubjectOmitted()
  {
    await using SmtpTestServer server = SmtpTestServer.Start();
    Sender sender = CreateEmailSender(server);
    Message message = CreateMessage(sender, subject: null);

    await _client.SendAsync(message, sender, _cancellationToken);
    await server.WaitForMessageAsync(_cancellationToken);

    MimeMessage mime = await ParseAsync(server.Data!);
    Assert.True(string.IsNullOrEmpty(mime.Subject));
    MailboxAddress from = Assert.IsType<MailboxAddress>(Assert.Single(mime.From));
    Assert.Equal("no-reply@example.com", from.Address);
    Assert.True(string.IsNullOrEmpty(from.Name));
  }

  [Fact(DisplayName = "SendAsync: it should omit CC and Bcc when only a To recipient is present.")]
  public async Task Given_OnlyToRecipient_When_SendAsync_Then_CcAndBccOmitted()
  {
    await using SmtpTestServer server = SmtpTestServer.Start();
    Sender sender = CreateEmailSender(server);
    Message message = CreateMessage(sender);

    await _client.SendAsync(message, sender, _cancellationToken);
    await server.WaitForMessageAsync(_cancellationToken);

    MimeMessage mime = await ParseAsync(server.Data!);
    Assert.Equal("ada@example.com", Assert.IsType<MailboxAddress>(Assert.Single(mime.To)).Address);
    Assert.Empty(mime.Cc);
    Assert.Empty(mime.Bcc);
    Assert.Equal(["ada@example.com"], server.Recipients);
  }

  [Theory(DisplayName = "SendAsync: it should deliver when the security mode does not require TLS.")]
  [InlineData(SmtpSecurityMode.None)]
  [InlineData(SmtpSecurityMode.StartTlsWhenAvailable)]
  public async Task Given_PlainSecurityMode_When_SendAsync_Then_Delivered(SmtpSecurityMode security)
  {
    await using SmtpTestServer server = SmtpTestServer.Start();
    Sender sender = CreateEmailSender(server, security: security);
    Message message = CreateMessage(sender);

    IReadOnlyDictionary<string, string> data = await _client.SendAsync(message, sender, _cancellationToken);
    await server.WaitForMessageAsync(_cancellationToken);

    Assert.Equal("1", data["AcceptedRecipients"]);
    Assert.Equal("Hello Ada", (await ParseAsync(server.Data!)).TextBody?.TrimEnd());
  }

  [Fact(DisplayName = "SendAsync: it should throw when the SMTP server requires STARTTLS and the stub does not offer it.")]
  public async Task Given_StartTls_When_SendAsync_Then_Throws()
  {
    await using SmtpTestServer server = SmtpTestServer.Start();
    Sender sender = CreateEmailSender(server, security: SmtpSecurityMode.StartTls);
    Message message = CreateMessage(sender);

    await Assert.ThrowsAnyAsync<Exception>(() => _client.SendAsync(message, sender, _cancellationToken));
    Assert.Null(server.Data);
  }

  [Fact(DisplayName = "SendAsync: it should throw when authentication fails.")]
  public async Task Given_AuthenticationFailure_When_SendAsync_Then_Throws()
  {
    await using SmtpTestServer server = SmtpTestServer.Start();
    Sender sender = CreateEmailSender(server, password: "enc:wrong-pass");
    Message message = CreateMessage(sender);

    AuthenticationException exception = await Assert.ThrowsAsync<AuthenticationException>(
      () => _client.SendAsync(message, sender, _cancellationToken));

    Assert.Contains("Authentication failed", exception.Message);
    Assert.False(server.Authenticated);
    Assert.Null(server.Data);
  }

  [Fact(DisplayName = "SendAsync: it should throw when a recipient is rejected.")]
  public async Task Given_RejectedRecipient_When_SendAsync_Then_Throws()
  {
    await using SmtpTestServer server = SmtpTestServer.Start();
    server.RejectRecipient = "ada@example.com";
    Sender sender = CreateEmailSender(server);
    Message message = CreateMessage(sender);

    await Assert.ThrowsAnyAsync<SmtpCommandException>(() => _client.SendAsync(message, sender, _cancellationToken));
  }

  [Fact(DisplayName = "SendAsync: it should throw when the SMTP host is unreachable.")]
  public async Task Given_UnreachableHost_When_SendAsync_Then_Throws()
  {
    SmtpTestServer server = SmtpTestServer.Start();
    ushort port = server.Port;
    await server.DisposeAsync();

    Sender sender = new(
      SenderId.NewId(realmId: null),
      new Email("no-reply@example.com"),
      new SmtpProviderSettings("127.0.0.1", port, SmtpSecurityMode.None, "mailer", "enc:smtp-pass"));
    Message message = CreateMessage(sender);

    await Assert.ThrowsAnyAsync<Exception>(() => _client.SendAsync(message, sender, _cancellationToken));
  }

  [Fact(DisplayName = "SendAsync: it should throw InvalidCastException when the sender is not configured for SMTP.")]
  public async Task Given_SendGridSender_When_SendAsync_Then_InvalidCastException()
  {
    Sender smtpSender = new(
      SenderId.NewId(realmId: null),
      new Email("no-reply@example.com"),
      new SmtpProviderSettings("127.0.0.1", 25, SmtpSecurityMode.None, "mailer", "enc:smtp-pass"));
    Sender sendGridSender = new(SenderId.NewId(realmId: null), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));
    Message message = CreateMessage(smtpSender);

    await Assert.ThrowsAsync<InvalidCastException>(() => _client.SendAsync(message, sendGridSender, _cancellationToken));
  }

  [Fact(DisplayName = "SendAsync: it should throw InvalidCastException when the sender is a phone sender.")]
  public async Task Given_PhoneSender_When_SendAsync_Then_InvalidCastException()
  {
    Sender smtpSender = new(
      SenderId.NewId(realmId: null),
      new Email("no-reply@example.com"),
      new SmtpProviderSettings("127.0.0.1", 25, SmtpSecurityMode.None, "mailer", "enc:smtp-pass"));
    Sender phoneSender = new(SenderId.NewId(realmId: null), new Phone("+15145550100", "CA"), new TwilioSettings("AC123", "token"));
    Message message = CreateMessage(smtpSender);

    await Assert.ThrowsAsync<InvalidCastException>(() => _client.SendAsync(message, phoneSender, _cancellationToken));
  }

  private Message CreateMessage(
    Sender sender,
    string? subject = "Welcome",
    TemplateContent? body = null,
    IReadOnlyCollection<Recipient>? recipients = null)
  {
    Template template = new(TemplateId.NewId(realmId: null), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    return new Message(
      MessageId.NewId(realmId: null),
      sender,
      recipients ?? [new Recipient(RecipientType.To, new Email("ada@example.com"))],
      template,
      _locale,
      body ?? TemplateContent.PlainText("enc:Hello Ada"),
      subject: subject is null ? null : new TemplateSubject(subject));
  }

  private static Sender CreateEmailSender(
    SmtpTestServer server,
    string? displayName = null,
    SmtpSecurityMode security = SmtpSecurityMode.None,
    string password = "enc:smtp-pass")
  {
    Sender sender = new(
      SenderId.NewId(realmId: null),
      new Email("no-reply@example.com"),
      new SmtpProviderSettings(server.Host, server.Port, security, "mailer", password));
    if (displayName is not null)
    {
      sender.Update(new Krakenar.Contracts.Optional<DisplayName>(new DisplayName(displayName)), description: null);
    }
    return sender;
  }

  private static async Task<MimeMessage> ParseAsync(string data)
  {
    using MemoryStream stream = new(Encoding.UTF8.GetBytes(data));
    return await MimeMessage.LoadAsync(stream);
  }
}
