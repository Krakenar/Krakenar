using Krakenar;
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
[Collection(nameof(KrakenarActivityCollection))]
public class SmtpProviderClientTests : IDisposable
{
  private readonly CancellationToken _cancellationToken;
  private readonly UniqueNameSettings _uniqueNameSettings = new();
  private readonly Locale _locale = new("en");

  private readonly Mock<IEncryptionManager> _encryptionManager = new();
  private readonly ServiceProvider _serviceProvider;
  private readonly IMessageClient _client;

  public SmtpProviderClientTests()
  {
    _cancellationToken = default;
    _encryptionManager.Setup(x => x.Decrypt(It.IsAny<string>())).Returns((string value) => value.StartsWith("enc:", StringComparison.Ordinal) ? value["enc:".Length..] : value);

    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Encryption:Key"] = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=",
        ["Http:TimeoutSeconds"] = "15",
        ["Smtp:TimeoutSeconds"] = "30"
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
    GC.SuppressFinalize(this);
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

  [Fact(DisplayName = "SendAsync: it should emit SMTP spans and metrics for connect, authenticate, send, and disconnect.")]
  public async Task Given_SuccessfulDelivery_When_SendAsync_Then_SmtpTelemetryEmitted()
  {
    using ActivityCollector collector = new();
    List<(string Instrument, string Operation, string Outcome, double? Duration)> measurements = [];
    using MeterListener listener = ListenToSmtpMetrics(measurements);

    await using SmtpTestServer server = SmtpTestServer.Start();
    Sender sender = CreateEmailSender(server);
    Message message = CreateMessage(sender);

    await _client.SendAsync(message, sender, _cancellationToken);
    await server.WaitForMessageAsync(_cancellationToken);

    Activity smtp = collector.Single("SMTP");
    Assert.Equal(ActivityKind.Client, smtp.Kind);
    Assert.Equal("smtp", smtp.GetTagItem("messaging.system.name"));
    Assert.Equal("send", smtp.GetTagItem("messaging.operation.name"));
    Assert.Equal(server.Host, smtp.GetTagItem("server.address"));
    Assert.Equal((int)server.Port, smtp.GetTagItem("server.port"));
    Assert.Null(smtp.GetTagItem("smtp.username"));
    Assert.Equal(ActivityStatusCode.Unset, smtp.Status);

    Assert.Equal("connect", collector.Single("SMTP connect").GetTagItem("krakenar.smtp.operation"));
    Assert.Equal("authenticate", collector.Single("SMTP authenticate").GetTagItem("krakenar.smtp.operation"));
    Assert.Equal("send", collector.Single("SMTP send").GetTagItem("krakenar.smtp.operation"));
    Assert.Equal("disconnect", collector.Single("SMTP disconnect").GetTagItem("krakenar.smtp.operation"));

    Assert.Contains(measurements, item => item.Instrument == "smtp.client.operation.duration" && item.Operation == "connect" && item.Outcome == "success" && item.Duration >= 0);
    Assert.Contains(measurements, item => item.Instrument == "smtp.client.operation.duration" && item.Operation == "authenticate" && item.Outcome == "success");
    Assert.Contains(measurements, item => item.Instrument == "smtp.client.operation.duration" && item.Operation == "send" && item.Outcome == "success");
    Assert.Contains(measurements, item => item.Instrument == "smtp.client.operation.duration" && item.Operation == "disconnect" && item.Outcome == "success");
    Assert.DoesNotContain(measurements, item => item.Instrument == "smtp.client.operation.failed");
  }

  [Fact(DisplayName = "SendAsync: it should mark SMTP spans as failed and count the error when authentication fails.")]
  public async Task Given_AuthenticationFailure_When_SendAsync_Then_SmtpTelemetryFailed()
  {
    using ActivityCollector collector = new();
    List<(string Instrument, string Operation, string Outcome, double? Duration)> measurements = [];
    using MeterListener listener = ListenToSmtpMetrics(measurements);

    await using SmtpTestServer server = SmtpTestServer.Start();
    Sender sender = CreateEmailSender(server, password: "enc:wrong-pass");
    Message message = CreateMessage(sender);

    await Assert.ThrowsAsync<AuthenticationException>(() => _client.SendAsync(message, sender, _cancellationToken));

    Activity smtp = collector.Single("SMTP");
    Assert.Equal(ActivityStatusCode.Error, smtp.Status);
    Assert.Equal(ActivityStatusCode.Unset, collector.Single("SMTP connect").Status);
    Assert.Equal(ActivityStatusCode.Error, collector.Single("SMTP authenticate").Status);

    Assert.Contains(measurements, item => item.Instrument == "smtp.client.operation.duration" && item.Operation == "authenticate" && item.Outcome == "error");
    Assert.Contains(measurements, item => item.Instrument == "smtp.client.operation.failed" && item.Operation == "authenticate" && item.Outcome == "error");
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

  [Fact(DisplayName = "SendAsync: it should time out when the SMTP server does not answer.")]
  public async Task Given_SilentSmtpServer_When_SendAsync_Then_TimeoutException()
  {
    await using SilentTcpServer server = SilentTcpServer.Start();

    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Encryption:Key"] = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=",
        ["Http:TimeoutSeconds"] = "15",
        ["Smtp:TimeoutSeconds"] = "1"
      })
      .Build();

    ServiceCollection services = new();
    services.AddSingleton(configuration);
    services.AddLogging();
    services.AddKrakenarInfrastructure();
    services.AddSingleton(_encryptionManager.Object);
    using ServiceProvider serviceProvider = services.BuildServiceProvider();
    IMessageClient client = serviceProvider.GetRequiredKeyedService<IMessageClient>(SenderProvider.SmtpProvider);

    Sender sender = new(
      SenderId.NewId(realmId: null),
      new Email("no-reply@example.com"),
      new SmtpProviderSettings("127.0.0.1", server.Port, SmtpSecurityMode.None, "mailer", "enc:smtp-pass"));
    Message message = CreateMessage(sender);

    long started = Stopwatch.GetTimestamp();
    Exception exception = await Assert.ThrowsAnyAsync<Exception>(() => client.SendAsync(message, sender, _cancellationToken));
    TimeSpan elapsed = Stopwatch.GetElapsedTime(started);

    Assert.True(exception is TimeoutException or OperationCanceledException or IOException, exception.GetType().FullName);
    Assert.True(elapsed < TimeSpan.FromSeconds(10), $"The silent SMTP server timed out after {elapsed}.");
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

  private static MeterListener ListenToSmtpMetrics(List<(string Instrument, string Operation, string Outcome, double? Duration)> measurements)
  {
    MeterListener listener = new()
    {
      InstrumentPublished = (instrument, meterListener) =>
      {
        if (instrument.Meter.Name == "Krakenar.Smtp")
        {
          meterListener.EnableMeasurementEvents(instrument);
        }
      }
    };
    listener.SetMeasurementEventCallback<double>((instrument, measurement, tags, _) =>
    {
      measurements.Add((instrument.Name, GetTag(tags, "smtp.operation"), GetTag(tags, "outcome"), measurement));
    });
    listener.SetMeasurementEventCallback<long>((instrument, _, tags, _) =>
    {
      measurements.Add((instrument.Name, GetTag(tags, "smtp.operation"), GetTag(tags, "outcome"), Duration: null));
    });
    listener.Start();
    return listener;
  }

  private static string GetTag(ReadOnlySpan<KeyValuePair<string, object?>> tags, string name)
  {
    foreach (KeyValuePair<string, object?> tag in tags)
    {
      if (tag.Key == name)
      {
        return tag.Value?.ToString() ?? string.Empty;
      }
    }
    return string.Empty;
  }
}
