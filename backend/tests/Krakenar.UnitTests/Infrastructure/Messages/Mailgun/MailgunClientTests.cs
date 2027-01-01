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

namespace Krakenar.Infrastructure.Messages.Mailgun;

[Trait(Traits.Category, Categories.Unit)]
public class MailgunClientTests : IDisposable
{
  private readonly CancellationToken _cancellationToken;
  private readonly UniqueNameSettings _uniqueNameSettings = new();
  private readonly Locale _locale = new("en");

  private readonly Mock<IEncryptionManager> _encryptionManager = new();
  private readonly StubHttpMessageHandler _handler = new();
  private readonly ServiceProvider _serviceProvider;
  private readonly IMessageClient _client;

  public MailgunClientTests()
  {
    _cancellationToken = default;
    _encryptionManager.Setup(x => x.Decrypt(It.IsAny<string>())).Returns((string value) => value.StartsWith("enc:", StringComparison.Ordinal) ? value["enc:".Length..] : value);

    _handler.Handler = (_, _) => new HttpResponseMessage(HttpStatusCode.OK)
    {
      ReasonPhrase = "OK",
      Content = new StringContent("{\"id\":\"mg-1\",\"message\":\"Queued. Thank you.\"}", Encoding.UTF8, "application/json")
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
    _client = _serviceProvider.GetRequiredKeyedService<IMessageClient>(SenderProvider.Mailgun);
  }

  public void Dispose()
  {
    _serviceProvider.Dispose();
    _handler.Dispose();
    GC.SuppressFinalize(this);
  }

  [Fact(DisplayName = "SendAsync: it should post a decrypted Mailgun form and return response data on success.")]
  public async Task Given_SuccessfulResponse_When_SendAsync_Then_FormPostedAndDataReturned()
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

    Assert.Equal("200", data["StatusCode"]);
    Assert.Equal(nameof(HttpStatusCode.OK), data["StatusText"]);
    Assert.Equal(bool.TrueString, data["IsSuccessStatusCode"]);
    Assert.Contains("Queued. Thank you.", data["Content"]);

    Assert.NotNull(_handler.LastRequest);
    Assert.Equal(HttpMethod.Post, _handler.LastRequest.Method);
    Assert.Equal("https://api.mailgun.net/v3/mg.example.com/messages", _handler.LastRequest.RequestUri?.ToString());
    Assert.Equal(Schemes.Basic, _handler.LastRequest.Headers.Authorization?.Scheme);
    Assert.Equal(Convert.ToBase64String(Encoding.UTF8.GetBytes("api:mg-key")), _handler.LastRequest.Headers.Authorization?.Parameter);

    Dictionary<string, List<string>> form = ParseMultipart(_handler.LastRequestBody!, _handler.LastRequest.Content!.Headers.ContentType);
    Assert.Equal(["\"Krakenar\" <no-reply@example.com>"], form["from"]);
    Assert.Equal(["Welcome"], form["subject"]);
    Assert.Equal(["Hello Ada"], form["text"]);
    Assert.Equal(["\"Ada\" <ada@example.com>"], form["to"]);
    Assert.Equal(["\"Grace\" <grace@example.com>"], form["cc"]);
    Assert.Equal(["alan@example.com"], form["bcc"]);
    Assert.False(form.ContainsKey("html"));

    _encryptionManager.Verify(x => x.Decrypt("enc:Hello Ada"), Times.Once);
    _encryptionManager.Verify(x => x.Decrypt("enc:mg-key"), Times.Once);
  }

  [Fact(DisplayName = "SendAsync: it should send HTML content in the html form field.")]
  public async Task Given_HtmlBody_When_SendAsync_Then_HtmlFieldPosted()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender, body: TemplateContent.Html("enc:<p>Hello</p>"));
    _encryptionManager.Setup(x => x.Decrypt("enc:<p>Hello</p>")).Returns("<p>Hello</p>");

    await _client.SendAsync(message, sender, _cancellationToken);

    Dictionary<string, List<string>> form = ParseMultipart(_handler.LastRequestBody!, _handler.LastRequest!.Content!.Headers.ContentType);
    Assert.Equal(["<p>Hello</p>"], form["html"]);
    Assert.False(form.ContainsKey("text"));
  }

  [Fact(DisplayName = "SendAsync: it should omit subject when the message has no subject.")]
  public async Task Given_NoSubject_When_SendAsync_Then_SubjectOmitted()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender, subject: null);

    await _client.SendAsync(message, sender, _cancellationToken);

    Dictionary<string, List<string>> form = ParseMultipart(_handler.LastRequestBody!, _handler.LastRequest!.Content!.Headers.ContentType);
    Assert.False(form.ContainsKey("subject"));
    Assert.Equal(["no-reply@example.com"], form["from"]);
  }

  [Fact(DisplayName = "SendAsync: it should omit CC and Bcc when only a To recipient is present.")]
  public async Task Given_OnlyToRecipient_When_SendAsync_Then_CcAndBccOmitted()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);

    await _client.SendAsync(message, sender, _cancellationToken);

    Dictionary<string, List<string>> form = ParseMultipart(_handler.LastRequestBody!, _handler.LastRequest!.Content!.Headers.ContentType);
    Assert.Equal(["ada@example.com"], form["to"]);
    Assert.False(form.ContainsKey("cc"));
    Assert.False(form.ContainsKey("bcc"));
  }

  [Fact(DisplayName = "SendAsync: it should throw MessageSendingException with response data when Mailgun fails.")]
  public async Task Given_ErrorResponse_When_SendAsync_Then_MessageSendingException()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);
    _handler.Handler = (_, _) => new HttpResponseMessage(HttpStatusCode.Unauthorized)
    {
      ReasonPhrase = "Unauthorized",
      Content = new StringContent("{\"message\":\"Invalid private key\"}", Encoding.UTF8, "application/json")
    };

    MessageSendingException exception = await Assert.ThrowsAsync<MessageSendingException>(
      () => _client.SendAsync(message, sender, _cancellationToken));

    Assert.NotNull(exception.ProviderData);
    Assert.Equal("401", exception.ProviderData["StatusCode"]);
    Assert.Equal(nameof(HttpStatusCode.Unauthorized), exception.ProviderData["StatusText"]);
    Assert.Equal(bool.FalseString, exception.ProviderData["IsSuccessStatusCode"]);
    Assert.Contains("Invalid private key", exception.ProviderData["Content"]);
  }

  [Fact(DisplayName = "SendAsync: it should throw MessageSendingException when Mailgun returns a server error.")]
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

  [Fact(DisplayName = "SendAsync: it should throw InvalidCastException when the sender is not configured for Mailgun.")]
  public async Task Given_SendGridSender_When_SendAsync_Then_InvalidCastException()
  {
    Sender sender = new(SenderId.NewId(realmId: null), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));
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

  [Fact(DisplayName = "SendAsync: it should include response headers in the returned data.")]
  public async Task Given_ResponseHeaders_When_SendAsync_Then_HeadersReturned()
  {
    Sender sender = CreateEmailSender();
    Message message = CreateMessage(sender);
    _handler.Handler = (_, _) =>
    {
      HttpResponseMessage response = new(HttpStatusCode.OK);
      response.Headers.Add("X-Mailgun-Id", "abc-123");
      return response;
    };

    IReadOnlyDictionary<string, string> data = await _client.SendAsync(message, sender, _cancellationToken);

    Assert.Contains("X-Mailgun-Id", data["Headers"]);
    Assert.Contains("abc-123", data["Headers"]);
  }

  [Fact(DisplayName = "SendAsync: it should use the sender domain name in the Mailgun request URI.")]
  public async Task Given_DomainName_When_SendAsync_Then_UriContainsDomain()
  {
    Sender sender = new(SenderId.NewId(realmId: null), new Email("no-reply@example.com"), new MailgunSettings("enc:mg-key", "mail.example.org"));
    Message message = CreateMessage(sender);

    await _client.SendAsync(message, sender, _cancellationToken);

    Assert.Equal("https://api.mailgun.net/v3/mail.example.org/messages", _handler.LastRequest?.RequestUri?.ToString());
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
    Sender sender = new(SenderId.NewId(realmId: null), new Email("no-reply@example.com"), new MailgunSettings("enc:mg-key", "mg.example.com"));
    if (displayName is not null)
    {
      sender.Update(new Contracts.Optional<DisplayName>(new DisplayName(displayName)), description: null);
    }
    return sender;
  }

  private static Dictionary<string, List<string>> ParseMultipart(string body, MediaTypeHeaderValue? contentType)
  {
    string boundary = contentType?.Parameters.First(parameter => parameter.Name == "boundary").Value?.Trim('"')
      ?? throw new InvalidOperationException("The multipart boundary is missing.");
    Dictionary<string, List<string>> form = [];
    foreach (string part in body.Split($"--{boundary}", StringSplitOptions.RemoveEmptyEntries))
    {
      string trimmed = part.Trim();
      if (trimmed is "--" or "")
      {
        continue;
      }

      int separator = trimmed.IndexOf("\r\n\r\n", StringComparison.Ordinal);
      if (separator < 0)
      {
        continue;
      }

      string headers = trimmed[..separator];
      string value = trimmed[(separator + 4)..].TrimEnd('\r', '\n');
      const string namePrefix = "name=";
      int nameIndex = headers.IndexOf(namePrefix, StringComparison.Ordinal);
      if (nameIndex < 0)
      {
        continue;
      }

      string name = headers[(nameIndex + namePrefix.Length)..].Trim().Trim('"');
      int end = name.IndexOfAny(['"', ';', '\r', '\n']);
      if (end >= 0)
      {
        name = name[..end];
      }

      if (!form.TryGetValue(name, out List<string>? values))
      {
        values = [];
        form[name] = values;
      }
      values.Add(value);
    }
    return form;
  }
}
