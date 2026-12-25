using Bogus;
using Krakenar.Client.Localization;
using Krakenar.Client.Messages;
using Krakenar.Client.Senders;
using Krakenar.Client.Templates;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Senders.Settings;
using Krakenar.Contracts.Templates;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
[Collection(nameof(MessagingE2ETests))]
public class MessageClientE2ETests : E2ETests
{
  private readonly Faker _faker = new();

  public MessageClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Messages should be managed correctly through the API client.")]
  public async Task Given_Realm_When_Client_Then_Success()
  {
    await InitializeRealmAsync();

    KrakenarSettings.Realm = Realm.UniqueSlug;
    using HttpClient languageClient = new();
    LanguageClient languages = new(languageClient, KrakenarSettings);
    using HttpClient messageClient = new();
    MessageClient messages = new(messageClient, KrakenarSettings);
    using HttpClient senderClient = new();
    SenderClient senders = new(senderClient, KrakenarSettings);
    using HttpClient templateClient = new();
    TemplateClient templates = new(templateClient, KrakenarSettings);

    await EnsureDefaultLanguageAsync(languages);

    Guid senderId = Guid.Parse("383cd630-70ba-488e-bbf1-aefc443f72bb");
    CreateOrReplaceSenderPayload createOrReplaceSender = new()
    {
      Email = new EmailPayload(_faker.Internet.Email()),
      DisplayName = _faker.Company.CompanyName(),
      SmtpProvider = new SmtpProviderSettingsDto("127.0.0.1", port: 1, SmtpSecurityMode.None, "e2e", "P@s$W0rD")
    };
    CreateOrReplaceSenderResult senderResult = await senders.CreateOrReplaceAsync(createOrReplaceSender, senderId, RequestOptions);
    Assert.NotNull(senderResult.Sender);
    Assert.Equal(SenderProvider.SmtpProvider, senderResult.Sender.Provider);

    Guid templateId = Guid.Parse("f7a676fd-24fc-4efd-ac09-d7a8924f475e");
    CreateOrReplaceTemplatePayload createOrReplaceTemplate = new()
    {
      UniqueName = "MultiFactorAuthentication",
      DisplayName = "Multi-Factor Authentication",
      Subject = "Your One-Time Password Code has arrived!",
      Content = new TemplateContentDto("text/plain", "Your One-Time Password Code has arrived!\n@Model.Variable(\"Code\")")
    };
    CreateOrReplaceTemplateResult templateResult = await templates.CreateOrReplaceAsync(createOrReplaceTemplate, templateId, RequestOptions);
    Assert.NotNull(templateResult.Template);

    string code = _faker.Random.ReplaceNumbers("######");
    SendMessagePayload payload = new(senderId.ToString(), createOrReplaceTemplate.UniqueName)
    {
      Locale = "en",
      IsDemo = true
    };
    payload.Recipients.Add(new RecipientPayload(new EmailPayload(_faker.Person.Email), _faker.Person.FullName));
    payload.Variables["Code"] = code;

    SendMessageResult sentMessages = await messages.SendAsync(payload, RequestOptions);
    Guid messageId = Assert.Single(sentMessages.Ids);

    MessageDto? message = await WaitUntilCompletedAsync(messages, messageId);
    Assert.NotNull(message);
    Assert.Equal(messageId, message.Id);
    Assert.Equal(payload.Recipients.Count, message.Recipients.Count);
    Assert.Equal(senderId, message.Sender.Id);
    Assert.Equal(templateId, message.Template.Id);
    Assert.Equal(payload.IgnoreUserLocale, message.IgnoreUserLocale);
    Assert.Equal(payload.Locale, message.RequestedLocale?.Code);
    Assert.Equal(payload.Variables["Code"], message.Variables["Code"]);
    Assert.Equal(payload.IsDemo, message.IsDemo);
    Assert.Equal(MessageStatus.Failed, message.Status);
    Assert.Contains(code, message.Body.Text);

    SearchMessagesPayload search = new()
    {
      Ids = [messageId],
      IsDemo = true,
      Search = new TextSearch(["Password"]),
      TemplateId = templateId,
      SenderId = senderId,
      Status = MessageStatus.Failed,
      Limit = 1
    };
    SearchResults<MessageDto> results = await messages.SearchAsync(search, RequestOptions);
    Assert.Equal(1, results.Total);
    message = Assert.Single(results.Items);
    Assert.Equal(messageId, message.Id);

    SendMessagePayload scheduled = new(senderId.ToString(), createOrReplaceTemplate.UniqueName)
    {
      Locale = "en",
      ScheduledOn = DateTime.UtcNow.AddHours(1)
    };
    scheduled.Recipients.Add(new RecipientPayload(new EmailPayload(_faker.Person.Email), _faker.Person.FullName));
    scheduled.Variables["Code"] = _faker.Random.ReplaceNumbers("######");
    SendMessageResult scheduledResult = await messages.SendAsync(scheduled, RequestOptions);
    Guid scheduledId = Assert.Single(scheduledResult.Ids);

    message = await messages.ReadAsync(scheduledId, RequestOptions);
    Assert.NotNull(message);
    Assert.Equal(MessageStatus.Pending, message.Status);

    message = await messages.CancelAsync(scheduledId, RequestOptions);
    Assert.Equal(scheduledId, message.Id);
    Assert.Equal(MessageStatus.Cancelled, message.Status);
  }

  private async Task EnsureDefaultLanguageAsync(LanguageClient languages)
  {
    LanguageDto? english = await languages.ReadAsync(id: null, locale: "en", isDefault: false, RequestOptions);
    if (english is null)
    {
      CreateOrReplaceLanguageResult result = await languages.CreateOrReplaceAsync(new CreateOrReplaceLanguagePayload("en"), id: null, RequestOptions);
      english = result.Language;
      Assert.NotNull(english);
    }
    if (!english.IsDefault)
    {
      _ = await languages.SetDefaultAsync(english.Id, RequestOptions);
    }
  }

  private async Task<MessageDto> WaitUntilCompletedAsync(MessageClient messages, Guid messageId)
  {
    DateTime deadline = DateTime.UtcNow.AddSeconds(30);
    MessageDto? message;
    do
    {
      message = await messages.ReadAsync(messageId, RequestOptions);
      Assert.NotNull(message);
      if (message.Status is MessageStatus.Failed or MessageStatus.Succeeded or MessageStatus.Cancelled)
      {
        return message;
      }

      await Task.Delay(TimeSpan.FromMilliseconds(500));
    }
    while (DateTime.UtcNow < deadline);

    return message;
  }
}
