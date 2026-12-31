using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Senders;
using Krakenar.Core;
using Krakenar.Core.Contacts;
using Krakenar.Core.Encryption;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Krakenar.Infrastructure.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class MessageClientTimeoutTests : IDisposable
{
  private readonly UniqueNameSettings _uniqueNameSettings = new();
  private readonly Locale _locale = new("en");

  private readonly Mock<IEncryptionManager> _encryptionManager = new();
  private readonly SilentHttpMessageHandler _handler = new();
  private readonly HttpClient _httpClient;
  private readonly ServiceProvider _serviceProvider;

  public MessageClientTimeoutTests()
  {
    _encryptionManager.Setup(x => x.Decrypt(It.IsAny<string>())).Returns((string value) => value.StartsWith("enc:") ? value["enc:".Length..] : value);

    _httpClient = new HttpClient(_handler);

    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Encryption:Key"] = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=",
        ["Timeouts:HttpSeconds"] = "1"
      })
      .Build();

    ServiceCollection services = new();
    services.AddSingleton(configuration);
    services.AddLogging();
    services.AddKrakenarInfrastructure();
    services.AddSingleton(_encryptionManager.Object);
    services.AddSingleton(_httpClient);
    _serviceProvider = services.BuildServiceProvider();
  }

  public void Dispose()
  {
    _serviceProvider.Dispose();
    _httpClient.Dispose();
    _handler.Dispose();
  }

  [Theory(DisplayName = "SendAsync: it should time out when an HTTP provider does not answer.")]
  [InlineData(SenderProvider.SendGrid)]
  [InlineData(SenderProvider.Mailgun)]
  [InlineData(SenderProvider.Twilio)]
  public async Task Given_SilentHttpProvider_When_SendAsync_Then_TimeoutException(SenderProvider provider)
  {
    IMessageClient client = _serviceProvider.GetRequiredKeyedService<IMessageClient>(provider);
    Sender sender = CreateSender(provider);
    Message message = CreateMessage(sender);

    long started = Stopwatch.GetTimestamp();
    TimeoutException exception = await Assert.ThrowsAsync<TimeoutException>(() => client.SendAsync(message, sender));
    TimeSpan elapsed = Stopwatch.GetElapsedTime(started);

    Assert.Contains("timed out after 00:00:01", exception.Message);
    Assert.True(elapsed < TimeSpan.FromSeconds(10), $"The silent provider timed out after {elapsed}.");
  }

  [Fact(DisplayName = "AddKrakenarInfrastructure: it should configure the HTTP client with the finite HTTP timeout.")]
  public void Given_Infrastructure_When_ResolvingHttpClient_Then_TimeoutConfigured()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Encryption:Key"] = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=",
        ["Timeouts:HttpSeconds"] = "1"
      })
      .Build();

    ServiceCollection services = new();
    services.AddSingleton(configuration);
    services.AddLogging();
    services.AddKrakenarInfrastructure();
    using ServiceProvider serviceProvider = services.BuildServiceProvider();

    HttpClient client = serviceProvider.GetRequiredService<HttpClient>();

    Assert.Equal(TimeSpan.FromSeconds(1), client.Timeout);
  }

  private Message CreateMessage(Sender sender)
  {
    Template template = new(TemplateId.NewId(realmId: null), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    Recipient recipient = sender.Kind == SenderKind.Phone
      ? new Recipient(RecipientType.To, phone: new Phone("+15148454636", "CA"))
      : new Recipient(RecipientType.To, new Email("ada@example.com"));
    return new Message(
      MessageId.NewId(realmId: null),
      sender,
      [recipient],
      template,
      _locale,
      TemplateContent.PlainText("enc:Hello Ada"),
      subject: new TemplateSubject("Welcome"));
  }

  private static Sender CreateSender(SenderProvider provider) => provider switch
  {
    SenderProvider.SendGrid => new(SenderId.NewId(realmId: null), new Email("no-reply@example.com"), new SendGridSettings("enc:sg-key")),
    SenderProvider.Mailgun => new(SenderId.NewId(realmId: null), new Email("no-reply@example.com"), new MailgunSettings("enc:mg-key", "mg.example.com")),
    SenderProvider.Twilio => new(SenderId.NewId(realmId: null), new Phone("+15145550100", "CA"), new TwilioSettings("AC123", "enc:twilio-token")),
    _ => throw new ArgumentOutOfRangeException(nameof(provider))
  };
}
