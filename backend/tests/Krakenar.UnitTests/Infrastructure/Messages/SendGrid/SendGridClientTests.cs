using System.Net;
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
using Krakenar.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Infrastructure.Messages.SendGrid;

[Trait(Traits.Category, Categories.Unit)]
public class SendGridClientTests : IDisposable
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly UniqueNameSettings _uniqueNameSettings = new();
  private readonly Locale _locale = new("en");

  private readonly Mock<IEncryptionManager> _encryptionManager = new();
  private readonly StubHttpMessageHandler _handler = new();
  private readonly HttpClient _httpClient;
  private readonly ServiceProvider _serviceProvider;
  private readonly IMessageClient _client;

  public SendGridClientTests()
  {
    _encryptionManager.Setup(x => x.Decrypt(It.IsAny<string>())).Returns((string value) => value.StartsWith("enc:") ? value["enc:".Length..] : value);

    _httpClient = new HttpClient(_handler);
    _handler.Handler = (_, _) => new HttpResponseMessage(HttpStatusCode.Accepted)
    {
      ReasonPhrase = "Accepted",
      Content = new StringContent(string.Empty)
    };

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
    services.AddSingleton(_httpClient);
    _serviceProvider = services.BuildServiceProvider();
    _client = _serviceProvider.GetRequiredKeyedService<IMessageClient>(SenderProvider.SendGrid);
  }

  public void Dispose()
  {
    _serviceProvider.Dispose();
    _httpClient.Dispose();
  }

  [Fact(DisplayName = "SendAsync: it should post a decrypted SendGrid payload and return response data on success.")]
  public async Task Given_SuccessfulResponse_When_SendAsync_Then_PayloadPostedAndDataReturned()
  {
    Sender sender = CreateEmailSender(displayName: "Krakenar");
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

    Assert.Equal("202", data["StatusCode"]);
    Assert.Equal(nameof(HttpStatusCode.Accepted), data["StatusText"]);
    Assert.Equal(bool.TrueString, data["IsSuccessStatusCode"]);
    Assert.Equal("Accepted", data["ReasonPhrase"]);

    Assert.NotNull(_handler.LastRequest);
    Assert.Equal(HttpMethod.Post, _handler.LastRequest.Method);
    Assert.Equal("https://api.sendgrid.com/v3/mail/send", _handler.LastRequest.RequestUri?.ToString());
    Assert.Equal(Schemes.Bearer, _handler.LastRequest.Headers.Authorization?.Scheme);
    Assert.Equal("sg-key", _handler.LastRequest.Headers.Authorization?.Parameter);
    Assert.Equal(_cancellationToken, _handler.LastCancellationToken);

    using JsonDocument document = JsonDocument.Parse(_handler.LastRequestBody!);
    JsonElement root = document.RootElement;
    Assert.Equal("Welcome", root.GetProperty("subject").GetString());
    Assert.Equal("no-reply@example.com", root.GetProperty("from").GetProperty("email").GetString());
    Assert.Equal("Krakenar", root.GetProperty("from").GetProperty("name").GetString());

    JsonElement content = Assert.Single(root.GetProperty("content").EnumerateArray());
    Assert.Equal(MediaTypeNames.Text.Plain, content.GetProperty("type").GetString());
    Assert.Equal("Hello Ada", content.GetProperty("value").GetString());

    JsonElement personalization = Assert.Single(root.GetProperty("personalizations").EnumerateArray());
    JsonElement to = Assert.Single(personalization.GetProperty("to").EnumerateArray());
    Assert.Equal("ada@example.com", to.GetProperty("email").GetString());
    Assert.Equal("Ada", to.GetProperty("name").GetString());
    JsonElement cc = Assert.Single(personalization.GetProperty("cc").EnumerateArray());
    Assert.Equal("grace@example.com", cc.GetProperty("email").GetString());
    JsonElement bcc = Assert.Single(personalization.GetProperty("bcc").EnumerateArray());
    Assert.Equal("alan@example.com", bcc.GetProperty("email").GetString());

    _encryptionManager.Verify(x => x.Decrypt("enc:Hello Ada"), Times.Once);
    _encryptionManager.Verify(x => x.Decrypt("enc:sg-key"), Times.Once);
  }

  [Fact(DisplayName = "SendAsync: it should send HTML content with the HTML media type.")]
  public async Task Given_HtmlBody_When_SendAsync_Then_HtmlContentPosted()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender, body: TemplateContent.Html("enc:<p>Hello</p>"));
    _encryptionManager.Setup(x => x.Decrypt("enc:<p>Hello</p>")).Returns("<p>Hello</p>");

    await _client.SendAsync(message, sender, _cancellationToken);

    using JsonDocument document = JsonDocument.Parse(_handler.LastRequestBody!);
    JsonElement content = Assert.Single(document.RootElement.GetProperty("content").EnumerateArray());
    Assert.Equal(MediaTypeNames.Text.Html, content.GetProperty("type").GetString());
    Assert.Equal("<p>Hello</p>", content.GetProperty("value").GetString());
  }

  [Fact(DisplayName = "SendAsync: it should omit CC and Bcc when only a To recipient is present.")]
  public async Task Given_OnlyToRecipient_When_SendAsync_Then_CcAndBccOmitted()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);

    await _client.SendAsync(message, sender, _cancellationToken);

    using JsonDocument document = JsonDocument.Parse(_handler.LastRequestBody!);
    JsonElement personalization = Assert.Single(document.RootElement.GetProperty("personalizations").EnumerateArray());
    Assert.False(personalization.TryGetProperty("cc", out JsonElement cc) && cc.ValueKind != JsonValueKind.Null);
    Assert.False(personalization.TryGetProperty("bcc", out JsonElement bcc) && bcc.ValueKind != JsonValueKind.Null);
  }

  [Fact(DisplayName = "SendAsync: it should send an empty subject when the message has no subject.")]
  public async Task Given_NoSubject_When_SendAsync_Then_EmptySubjectPosted()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender, subject: null);

    await _client.SendAsync(message, sender, _cancellationToken);

    using JsonDocument document = JsonDocument.Parse(_handler.LastRequestBody!);
    Assert.Equal(string.Empty, document.RootElement.GetProperty("subject").GetString());
  }

  [Fact(DisplayName = "SendAsync: it should throw MessageSendingException with response data when SendGrid fails.")]
  public async Task Given_ErrorResponse_When_SendAsync_Then_MessageSendingException()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);
    _handler.Handler = (_, _) => new HttpResponseMessage(HttpStatusCode.Unauthorized)
    {
      ReasonPhrase = "Unauthorized",
      Content = new StringContent("{\"errors\":[{\"message\":\"invalid api key\"}]}", Encoding.UTF8, "application/json")
    };

    MessageSendingException exception = await Assert.ThrowsAsync<MessageSendingException>(
      () => _client.SendAsync(message, sender, _cancellationToken));

    Assert.NotNull(exception.ProviderData);
    Assert.Equal("401", exception.ProviderData["StatusCode"]);
    Assert.Equal(nameof(HttpStatusCode.Unauthorized), exception.ProviderData["StatusText"]);
    Assert.Equal(bool.FalseString, exception.ProviderData["IsSuccessStatusCode"]);
    Assert.Contains("invalid api key", exception.ProviderData["Content"]);
  }

  [Fact(DisplayName = "SendAsync: it should throw MessageSendingException when SendGrid returns a server error.")]
  public async Task Given_ServerError_When_SendAsync_Then_MessageSendingException()
  {
    Sender sender = CreateEmailSender();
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

  [Fact(DisplayName = "SendAsync: it should throw InvalidCastException when the sender is not configured for SendGrid.")]
  public async Task Given_MailgunSender_When_SendAsync_Then_InvalidCastException()
  {
    Sender sender = new(SenderId.NewId(realmId: null), new Email("no-reply@example.com"), new MailgunSettings("key", "mg.example.com"));
    Message message = CreateMessage(CreateEmailSender());

    await Assert.ThrowsAsync<InvalidCastException>(() => _client.SendAsync(message, sender, _cancellationToken));
    Assert.Null(_handler.LastRequest);
  }

  [Fact(DisplayName = "SendAsync: it should throw InvalidCastException when the sender is a phone sender.")]
  public async Task Given_PhoneSender_When_SendAsync_Then_InvalidCastException()
  {
    Sender emailSender = CreateEmailSender();
    Sender phoneSender = new(SenderId.NewId(realmId: null), new Phone("+15145550100", "CA"), new TwilioSettings("AC123", "token"));
    Message message = CreateMessage(emailSender);

    await Assert.ThrowsAsync<InvalidCastException>(() => _client.SendAsync(message, phoneSender, _cancellationToken));
    Assert.Null(_handler.LastRequest);
  }

  [Fact(DisplayName = "SendAsync: it should forward the cancellation token to HttpClient.")]
  public async Task Given_CancellationToken_When_SendAsync_Then_TokenForwarded()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);
    using CancellationTokenSource cts = new();

    await _client.SendAsync(message, sender, cts.Token);

    Assert.Equal(cts.Token, _handler.LastCancellationToken);
  }

  [Fact(DisplayName = "SendAsync: it should include response headers in the returned data.")]
  public async Task Given_ResponseHeaders_When_SendAsync_Then_HeadersReturned()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);
    _handler.Handler = (_, _) =>
    {
      HttpResponseMessage response = new(HttpStatusCode.Accepted);
      response.Headers.Add("X-Message-Id", "abc-123");
      return response;
    };

    IReadOnlyDictionary<string, string> data = await _client.SendAsync(message, sender, _cancellationToken);

    Assert.Contains("X-Message-Id", data["Headers"]);
    Assert.Contains("abc-123", data["Headers"]);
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

  private static Sender CreateEmailSender(string? displayName = null)
  {
    Sender sender = new(SenderId.NewId(realmId: null), new Email("no-reply@example.com"), new SendGridSettings("enc:sg-key"));
    if (displayName is not null)
    {
      sender.Update(new Contracts.Optional<DisplayName>(new DisplayName(displayName)), description: null);
    }
    return sender;
  }
}
