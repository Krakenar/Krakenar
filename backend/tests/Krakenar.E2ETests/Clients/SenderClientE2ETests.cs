using Bogus;
using Krakenar.Client.Senders;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Senders.Settings;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
[Collection(nameof(MessagingE2ETests))]
public class SenderClientE2ETests : E2ETests
{
  private readonly Faker _faker = new();

  public SenderClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Senders should be managed correctly through the API client.")]
  public async Task Given_Realm_When_Client_Then_Success()
  {
    await InitializeRealmAsync();

    using HttpClient httpClient = new();
    KrakenarSettings.Realm = Realm.UniqueSlug;
    SenderClient senders = new(httpClient, KrakenarSettings);

    Guid id = Guid.Parse("8c0bd581-6b87-431b-9144-a8e39fc61c63");
    SenderDto? sender = await senders.ReadAsync(id, kind: null, RequestOptions);

    CreateOrReplaceSenderPayload createOrReplaceSender = CreateSmtpSender(_faker.Internet.Email());
    CreateOrReplaceSenderResult senderResult = await senders.CreateOrReplaceAsync(createOrReplaceSender, id, RequestOptions);
    Assert.Equal(senderResult.Created, sender is null);
    sender = senderResult.Sender;
    Assert.NotNull(sender);
    Assert.Equal(id, sender.Id);
    Assert.Equal(SenderKind.Email, sender.Kind);
    Assert.Equal(SenderProvider.SmtpProvider, sender.Provider);
    Assert.Equal(createOrReplaceSender.Email?.Address, sender.Email?.Address);
    AssertSmtpSettings(createOrReplaceSender.SmtpProvider, sender.SmtpProvider);

    UpdateSenderPayload updateSender = new()
    {
      DisplayName = new Optional<string>($" {_faker.Company.CompanyName()} "),
      Description = new Optional<string>("  This is the default SMTP sender.  ")
    };
    sender = await senders.UpdateAsync(id, updateSender, RequestOptions);
    Assert.NotNull(sender);
    Assert.Equal(createOrReplaceSender.Email?.Address, sender.Email?.Address);
    Assert.Equal(updateSender.DisplayName.Value?.Trim(), sender.DisplayName);
    Assert.Equal(updateSender.Description.Value?.Trim(), sender.Description);
    AssertSmtpSettings(createOrReplaceSender.SmtpProvider, sender.SmtpProvider);

    sender = await senders.SetDefaultAsync(id, RequestOptions);
    Assert.True(sender.IsDefault);

    sender = await senders.ReadAsync(id: null, SenderKind.Email, RequestOptions);
    Assert.NotNull(sender);
    Assert.Equal(id, sender.Id);
    AssertSmtpSettings(createOrReplaceSender.SmtpProvider, sender.SmtpProvider);

    SearchSendersPayload searchSenders = new()
    {
      Kind = SenderKind.Email,
      Provider = SenderProvider.SmtpProvider,
      Ids = [sender.Id],
      Limit = 1
    };
    SearchResults<SenderDto> results = await senders.SearchAsync(searchSenders, RequestOptions);
    Assert.Equal(1, results.Total);
    sender = Assert.Single(results.Items);
    Assert.Equal(id, sender.Id);
    AssertSmtpSettings(createOrReplaceSender.SmtpProvider, sender.SmtpProvider);

    createOrReplaceSender = CreateSmtpSender(_faker.Internet.Email());
    senderResult = await senders.CreateOrReplaceAsync(createOrReplaceSender, id: null, RequestOptions);
    Assert.True(senderResult.Created);
    sender = senderResult.Sender;
    Assert.NotNull(sender);
    Guid otherId = sender.Id;

    sender = await senders.SetDefaultAsync(sender.Id, RequestOptions);
    Assert.NotNull(sender);
    Assert.True(sender.IsDefault);

    sender = await senders.SetDefaultAsync(id, RequestOptions);
    Assert.NotNull(sender);
    Assert.Equal(id, sender.Id);
    Assert.True(sender.IsDefault);

    sender = await senders.DeleteAsync(otherId, RequestOptions);
    Assert.NotNull(sender);
    Assert.Equal(otherId, sender.Id);
    AssertSmtpSettings(createOrReplaceSender.SmtpProvider, sender.SmtpProvider);
  }

  private static CreateOrReplaceSenderPayload CreateSmtpSender(string email) => new()
  {
    Email = new EmailPayload(email),
    SmtpProvider = new SmtpProviderSettingsDto("127.0.0.1", port: 1, SmtpSecurityMode.None, "e2e", "P@s$W0rD")
  };

  private static void AssertSmtpSettings(SmtpProviderSettingsDto? expected, SmtpProviderSettingsDto? actual)
  {
    Assert.NotNull(expected);
    Assert.NotNull(actual);
    Assert.Equal(expected.Host, actual.Host);
    Assert.Equal(expected.Port, actual.Port);
    Assert.Equal(expected.Security, actual.Security);
    Assert.Equal(expected.Username, actual.Username);
    Assert.Equal("<REDACTED>", actual.Password);
    Assert.NotEqual(expected.Password, actual.Password);
  }
}
