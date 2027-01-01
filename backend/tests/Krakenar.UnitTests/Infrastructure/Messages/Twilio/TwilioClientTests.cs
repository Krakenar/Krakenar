using Krakenar.Client;
using Krakenar.Contracts;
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

namespace Krakenar.Infrastructure.Messages.Twilio;

[Trait(Traits.Category, Categories.Unit)]
public class TwilioClientTests : IDisposable
{
  private readonly CancellationToken _cancellationToken;
  private readonly UniqueNameSettings _uniqueNameSettings = new();
  private readonly Locale _locale = new("en");
  private readonly Phone _senderPhone = new("+15145550100", "CA");
  private readonly Phone _recipientPhone = new("+15148454636", "CA");

  private readonly Mock<IEncryptionManager> _encryptionManager = new();
  private readonly StubHttpMessageHandler _handler = new();
  private readonly ServiceProvider _serviceProvider;
  private readonly IMessageClient _client;

  public TwilioClientTests()
  {
    _cancellationToken = default;
    _encryptionManager.Setup(x => x.Decrypt(It.IsAny<string>())).Returns((string value) => value.StartsWith("enc:", StringComparison.Ordinal) ? value["enc:".Length..] : value);

    _handler.Handler = (_, _) => new HttpResponseMessage(HttpStatusCode.Created)
    {
      ReasonPhrase = "Created",
      Content = new StringContent("{\"sid\":\"SM123\",\"status\":\"queued\"}", Encoding.UTF8, "application/json")
    };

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
    services.AddHttpClient();
    services.AddKrakenarInfrastructure();
    services.AddSingleton(_encryptionManager.Object);
    services.ConfigureHttpClientDefaults(builder => builder.ConfigurePrimaryHttpMessageHandler(() => _handler));
    _serviceProvider = services.BuildServiceProvider();
    _client = _serviceProvider.GetRequiredKeyedService<IMessageClient>(SenderProvider.Twilio);
  }

  public void Dispose()
  {
    _serviceProvider.Dispose();
    _handler.Dispose();
    GC.SuppressFinalize(this);
  }

  [Fact(DisplayName = "SendAsync: it should post a decrypted Twilio form and return response data on success.")]
  public async Task Given_SuccessfulResponse_When_SendAsync_Then_FormPostedAndDataReturned()
  {
    Sender sender = CreatePhoneSender();
    Message message = CreateMessage(sender);

    IReadOnlyDictionary<string, string> data = await _client.SendAsync(message, sender, _cancellationToken);

    Assert.Equal("201", data["StatusCode"]);
    Assert.Equal(nameof(HttpStatusCode.Created), data["StatusText"]);
    Assert.Equal(bool.TrueString, data["IsSuccessStatusCode"]);
    Assert.Contains("SM123", data["Content"]);

    Assert.NotNull(_handler.LastRequest);
    Assert.Equal(HttpMethod.Post, _handler.LastRequest.Method);
    Assert.Equal("https://api.twilio.com/2010-04-01/Accounts/AC123/Messages.json", _handler.LastRequest.RequestUri?.ToString());
    Assert.Equal(Schemes.Basic, _handler.LastRequest.Headers.Authorization?.Scheme);
    Assert.Equal(Convert.ToBase64String(Encoding.UTF8.GetBytes("AC123:twilio-token")), _handler.LastRequest.Headers.Authorization?.Parameter);

    Assert.Equal("application/x-www-form-urlencoded", _handler.LastRequest.Content?.Headers.ContentType?.MediaType);

    Dictionary<string, string> form = ParseForm(_handler.LastRequestBody!);
    Assert.Equal(_senderPhone.FormatToE164(), form["From"]);
    Assert.Equal(_recipientPhone.FormatToE164(), form["To"]);
    Assert.Equal("Hello Ada", form["Body"]);

    _encryptionManager.Verify(x => x.Decrypt("enc:Hello Ada"), Times.Once);
    _encryptionManager.Verify(x => x.Decrypt("enc:twilio-token"), Times.Once);
  }

  [Fact(DisplayName = "SendAsync: it should form-encode special characters in the decrypted body.")]
  public async Task Given_SpecialCharactersInBody_When_SendAsync_Then_FormEncoded()
  {
    Sender sender = CreatePhoneSender();
    Message message = CreateMessage(sender, body: TemplateContent.PlainText("enc:Hello Ada & Bob + 50%"));

    await _client.SendAsync(message, sender, _cancellationToken);

    Dictionary<string, string> form = ParseForm(_handler.LastRequestBody!);
    Assert.Equal("Hello Ada & Bob + 50%", form["Body"]);
    Assert.Contains("Body=Hello+Ada+%26+Bob+%2B+50%25", _handler.LastRequestBody);
  }

  [Fact(DisplayName = "SendAsync: it should use the account SID in the Twilio request URI.")]
  public async Task Given_AccountSid_When_SendAsync_Then_UriContainsAccountSid()
  {
    Sender sender = new(SenderId.NewId(realmId: null), _senderPhone, new TwilioSettings("ACother", "enc:twilio-token"));
    Message message = CreateMessage(sender);

    await _client.SendAsync(message, sender, _cancellationToken);

    Assert.Equal("https://api.twilio.com/2010-04-01/Accounts/ACother/Messages.json", _handler.LastRequest?.RequestUri?.ToString());
  }

  [Fact(DisplayName = "SendAsync: it should throw ArgumentException when the message has more than one recipient.")]
  public async Task Given_MultipleRecipients_When_SendAsync_Then_ArgumentException()
  {
    Sender sender = CreatePhoneSender();
    Message message = CreateMessage(
      sender,
      recipients:
      [
        new Recipient(RecipientType.To, phone: _recipientPhone),
        new Recipient(RecipientType.CC, phone: new Phone("+15145550199", "CA"))
      ]);

    ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(
      () => _client.SendAsync(message, sender, _cancellationToken));

    Assert.Equal("message", exception.ParamName);
    Assert.Null(_handler.LastRequest);
  }

  [Fact(DisplayName = "SendAsync: it should throw InvalidOperationException when the recipient has no phone number.")]
  public async Task Given_RecipientWithoutPhone_When_SendAsync_Then_InvalidOperationException()
  {
    Sender emailSender = new(SenderId.NewId(realmId: null), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));
    Sender phoneSender = CreatePhoneSender();
    Message message = CreateEmailMessage(emailSender);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _client.SendAsync(message, phoneSender, _cancellationToken));

    Assert.Equal("The recipient phone is required.", exception.Message);
    Assert.Null(_handler.LastRequest);
  }

  [Fact(DisplayName = "SendAsync: it should throw MessageSendingException with response data when Twilio fails.")]
  public async Task Given_ErrorResponse_When_SendAsync_Then_MessageSendingException()
  {
    Sender sender = CreatePhoneSender();
    Message message = CreateMessage(sender);
    _handler.Handler = (_, _) => new HttpResponseMessage(HttpStatusCode.Unauthorized)
    {
      ReasonPhrase = "Unauthorized",
      Content = new StringContent("{\"message\":\"Authenticate\",\"code\":20003}", Encoding.UTF8, "application/json")
    };

    MessageSendingException exception = await Assert.ThrowsAsync<MessageSendingException>(
      () => _client.SendAsync(message, sender, _cancellationToken));

    Assert.NotNull(exception.ProviderData);
    Assert.Equal("401", exception.ProviderData["StatusCode"]);
    Assert.Equal(nameof(HttpStatusCode.Unauthorized), exception.ProviderData["StatusText"]);
    Assert.Equal(bool.FalseString, exception.ProviderData["IsSuccessStatusCode"]);
    Assert.Contains("Authenticate", exception.ProviderData["Content"]);
  }

  [Fact(DisplayName = "SendAsync: it should throw MessageSendingException when Twilio returns a server error.")]
  public async Task Given_ServerError_When_SendAsync_Then_MessageSendingException()
  {
    Sender sender = CreatePhoneSender();
    Message message = CreateMessage(sender);
    _handler.Handler = (_, _) => new HttpResponseMessage(HttpStatusCode.InternalServerError)
    {
      Content = new StringContent("unavailable")
    };

    MessageSendingException exception = await Assert.ThrowsAsync<MessageSendingException>(
      () => _client.SendAsync(message, sender, _cancellationToken));

    Assert.Equal("500", exception.ProviderData?["StatusCode"]);
    Assert.Equal("unavailable", exception.ProviderData?["Content"]);
  }

  [Fact(DisplayName = "SendAsync: it should throw InvalidCastException when the sender is not configured for Twilio.")]
  public async Task Given_SendGridSender_When_SendAsync_Then_InvalidCastException()
  {
    Sender phoneSender = CreatePhoneSender();
    Sender emailSender = new(SenderId.NewId(realmId: null), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));
    Message message = CreateMessage(phoneSender);

    await Assert.ThrowsAsync<InvalidCastException>(() => _client.SendAsync(message, emailSender, _cancellationToken));
    Assert.Null(_handler.LastRequest);
  }

  [Fact(DisplayName = "SendAsync: it should include response headers in the returned data.")]
  public async Task Given_ResponseHeaders_When_SendAsync_Then_HeadersReturned()
  {
    Sender sender = CreatePhoneSender();
    Message message = CreateMessage(sender);
    _handler.Handler = (_, _) =>
    {
      HttpResponseMessage response = new(HttpStatusCode.Created);
      response.Headers.Add("X-Twilio-Id", "SM123");
      return response;
    };

    IReadOnlyDictionary<string, string> data = await _client.SendAsync(message, sender, _cancellationToken);

    Assert.Contains("X-Twilio-Id", data["Headers"]);
    Assert.Contains("SM123", data["Headers"]);
  }

  private Message CreateMessage(
    Sender sender,
    TemplateContent? body = null,
    IReadOnlyCollection<Recipient>? recipients = null)
  {
    Template template = new(TemplateId.NewId(realmId: null), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    return new Message(
      MessageId.NewId(realmId: null),
      sender,
      recipients ?? [new Recipient(RecipientType.To, phone: _recipientPhone)],
      template,
      _locale,
      body ?? TemplateContent.PlainText("enc:Hello Ada"));
  }

  private Message CreateEmailMessage(Sender sender)
  {
    Template template = new(TemplateId.NewId(realmId: null), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    return new Message(
      MessageId.NewId(realmId: null),
      sender,
      [new Recipient(RecipientType.To, new Email("ada@example.com"))],
      template,
      _locale,
      TemplateContent.PlainText("enc:Hello Ada"));
  }

  private Sender CreatePhoneSender()
    => new(SenderId.NewId(realmId: null), _senderPhone, new TwilioSettings("AC123", "enc:twilio-token"));

  private static Dictionary<string, string> ParseForm(string body)
  {
    Dictionary<string, string> form = [];
    foreach (string pair in body.Split('&', StringSplitOptions.RemoveEmptyEntries))
    {
      string[] parts = pair.Split('=', 2);
      string key = Uri.UnescapeDataString(parts[0].Replace('+', ' '));
      string value = parts.Length > 1 ? Uri.UnescapeDataString(parts[1].Replace('+', ' ')) : string.Empty;
      form[key] = value;
    }
    return form;
  }
}
