using Krakenar.Contracts;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Senders.Settings;
using Krakenar.Core;
using Krakenar.Core.Contacts;
using Krakenar.Core.Encryption;
using Krakenar.Core.Realms;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Senders;

[Trait(Traits.Category, Categories.Integration)]
public class SenderIntegrationTests : IntegrationTests
{
  private const string SendGridSecret = "SG.secret";
  private const string TwilioToken = "twilio-token";
  private const string PhoneNumber = "+15148454636";

  private readonly IEncryptionManager _encryptionManager;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ISenderRepository _senderRepository;
  private readonly ISenderService _senderService;
  private readonly ITokenManager _tokenManager;

  private Sender _sender = null!;

  public SenderIntegrationTests()
  {
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _senderRepository = ServiceProvider.GetRequiredService<ISenderRepository>();
    _senderService = ServiceProvider.GetRequiredService<ISenderService>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _sender = CreateEmailSender("noreply@example.com", "No-Reply", isDefault: true);
    await _senderRepository.SaveAsync(_sender);
  }

  [Fact(DisplayName = "It should create a new email sender.")]
  public async Task Given_NotExist_When_CreateOrReplace_Then_Created()
  {
    CreateOrReplaceSenderPayload payload = new()
    {
      Email = new EmailPayload(" support@example.com "),
      DisplayName = " Support ",
      Description = "  Customer support mailbox.  ",
      SendGrid = new SendGridSettingsDto(SendGridSecret)
    };

    Guid id = Guid.NewGuid();
    CreateOrReplaceSenderResult result = await _senderService.CreateOrReplaceAsync(payload, id);
    Assert.True(result.Created);

    SenderDto sender = result.Sender;
    Assert.Equal(id, sender.Id);
    Assert.Equal(3, sender.Version);
    Assert.Equal(SenderKind.Email, sender.Kind);
    Assert.False(sender.IsDefault);
    Assert.Equal("support@example.com", sender.Email?.Address);
    Assert.Equal("Support", sender.DisplayName);
    Assert.Equal("Customer support mailbox.", sender.Description);
    Assert.Equal(SenderProvider.SendGrid, sender.Provider);
    AssertRedactedSecret(sender.SendGrid?.ApiKey);
    Assert.Equal(Context.Realm?.Id.ToGuid(), sender.Realm?.Id);
    AssertActor(sender.CreatedBy);

    Sender? persisted = await _senderRepository.LoadAsync(new SenderId(Context.RealmId, id));
    Assert.NotNull(persisted);
    Assert.Equal("support@example.com", persisted.Email.Address);
    Assert.False(persisted.IsDefault);
    Assert.Equal("Support", persisted.DisplayName?.Value);
    Assert.Equal("Customer support mailbox.", persisted.Description?.Value);
    await AssertPersistedSendGridSecret(id, SendGridSecret);
  }

  [Fact(DisplayName = "It should create the first sender of a kind as default.")]
  public async Task Given_NoPhoneSender_When_CreateOrReplace_Then_Default()
  {
    CreateOrReplaceSenderPayload payload = new()
    {
      Phone = new PhonePayload(PhoneNumber, "CA"),
      Twilio = new TwilioSettingsDto("AC123", TwilioToken)
    };

    CreateOrReplaceSenderResult result = await _senderService.CreateOrReplaceAsync(payload);
    Assert.True(result.Created);
    Assert.Equal(SenderKind.Phone, result.Sender.Kind);
    Assert.True(result.Sender.IsDefault);
    Assert.Equal("CA", result.Sender.Phone?.CountryCode);
    Assert.Equal(PhoneNumber, result.Sender.Phone?.Number);
    Assert.Equal(PhoneNumber, result.Sender.Phone?.E164Formatted);
    Assert.Equal("AC123", result.Sender.Twilio?.AccountSid);
    AssertRedactedSecret(result.Sender.Twilio?.AuthenticationToken);

    Sender? persisted = await _senderRepository.LoadDefaultAsync(SenderKind.Phone);
    Assert.NotNull(persisted);
    Assert.Equal(result.Sender.Id, persisted.EntityId);
    Assert.Equal(TwilioToken, _encryptionManager.Decrypt(((TwilioSettings)persisted.Settings).AuthenticationToken));
  }

  [Fact(DisplayName = "It should replace an existing sender.")]
  public async Task Given_Exist_When_CreateOrReplace_Then_Replaced()
  {
    CreateOrReplaceSenderPayload payload = new()
    {
      Email = new EmailPayload("admin@example.com"),
      DisplayName = "Administrator",
      Description = "Replaced sender.",
      SendGrid = new SendGridSettingsDto("SG.replaced")
    };

    CreateOrReplaceSenderResult result = await _senderService.CreateOrReplaceAsync(payload, _sender.EntityId);
    Assert.False(result.Created);
    Assert.Equal(_sender.EntityId, result.Sender.Id);
    Assert.True(result.Sender.IsDefault);
    Assert.Equal("admin@example.com", result.Sender.Email?.Address);
    AssertRedactedSecret(result.Sender.SendGrid?.ApiKey);

    Sender? persisted = await _senderRepository.LoadAsync(_sender.Id);
    Assert.NotNull(persisted);
    Assert.Equal("admin@example.com", persisted.Email.Address);
    Assert.Equal("SG.replaced", _encryptionManager.Decrypt(((SendGridSettings)persisted.Settings).ApiKey));
  }

  [Fact(DisplayName = "It should update an existing sender.")]
  public async Task Given_Exist_When_Update_Then_Updated()
  {
    UpdateSenderPayload payload = new()
    {
      Email = new EmailPayload("contact@example.com"),
      DisplayName = new Optional<string>(" Contact "),
      Description = new Optional<string>("  Contact mailbox.  "),
      SendGrid = new SendGridSettingsDto("SG.updated")
    };

    SenderDto sender = await _senderService.UpdateAsync(_sender.EntityId, payload);
    Assert.Equal("contact@example.com", sender.Email?.Address);
    Assert.Equal("Contact", sender.DisplayName);
    Assert.Equal("Contact mailbox.", sender.Description);
    AssertRedactedSecret(sender.SendGrid?.ApiKey);

    Sender? persisted = await _senderRepository.LoadAsync(_sender.Id);
    Assert.NotNull(persisted);
    Assert.Equal("contact@example.com", persisted.Email.Address);
    Assert.Equal("Contact", persisted.DisplayName?.Value);
    Assert.Equal("Contact mailbox.", persisted.Description?.Value);
    Assert.Equal("SG.updated", _encryptionManager.Decrypt(((SendGridSettings)persisted.Settings).ApiKey));
  }

  [Fact(DisplayName = "It should set a sender as default.")]
  public async Task Given_Sender_When_SetDefault_Then_DefaultChanged()
  {
    CreateOrReplaceSenderResult created = await _senderService.CreateOrReplaceAsync(new CreateOrReplaceSenderPayload
    {
      Email = new EmailPayload("support@example.com"),
      SendGrid = new SendGridSettingsDto(SendGridSecret)
    });
    Assert.False(created.Sender.IsDefault);
    AssertRedactedSecret(created.Sender.SendGrid?.ApiKey);

    SenderDto sender = await _senderService.SetDefaultAsync(created.Sender.Id);
    Assert.True(sender.IsDefault);
    AssertRedactedSecret(sender.SendGrid?.ApiKey);

    Sender? previous = await _senderRepository.LoadAsync(_sender.Id);
    Assert.NotNull(previous);
    Assert.False(previous.IsDefault);

    Sender? current = await _senderRepository.LoadDefaultAsync(SenderKind.Email);
    Assert.NotNull(current);
    Assert.Equal(created.Sender.Id, current.EntityId);
  }

  [Fact(DisplayName = "It should throw CannotDeleteDefaultSenderException when deleting the default sender while another exists.")]
  public async Task Given_DefaultSenderWithSibling_When_Delete_Then_CannotDeleteDefaultSenderException()
  {
    await _senderService.CreateOrReplaceAsync(new CreateOrReplaceSenderPayload
    {
      Email = new EmailPayload("support@example.com"),
      SendGrid = new SendGridSettingsDto(SendGridSecret)
    });

    CannotDeleteDefaultSenderException exception = await Assert.ThrowsAsync<CannotDeleteDefaultSenderException>(
      () => _senderService.DeleteAsync(_sender.EntityId));
    Assert.Equal(Context.RealmId?.ToGuid(), exception.Data["RealmId"]);
    Assert.Equal(_sender.EntityId, exception.Data["SenderId"]);
    Assert.Equal(SenderKind.Email, exception.Data["SenderKind"]);

    Sender? persisted = await _senderRepository.LoadAsync(_sender.Id);
    Assert.NotNull(persisted);
    Assert.True(persisted.IsDefault);
  }

  [Fact(DisplayName = "It should delete the last default sender.")]
  public async Task Given_LastDefaultSender_When_Delete_Then_Deleted()
  {
    SenderDto sender = await _senderService.DeleteAsync(_sender.EntityId);
    Assert.Equal(_sender.EntityId, sender.Id);
    AssertRedactedSecret(sender.SendGrid?.ApiKey);
    Assert.Null(await _senderService.ReadAsync(_sender.EntityId));
    Assert.Null(await _senderService.ReadAsync(kind: SenderKind.Email));
  }

  [Fact(DisplayName = "It should delete a non-default sender.")]
  public async Task Given_NonDefaultSender_When_Delete_Then_Deleted()
  {
    CreateOrReplaceSenderResult created = await _senderService.CreateOrReplaceAsync(new CreateOrReplaceSenderPayload
    {
      Email = new EmailPayload("support@example.com"),
      SendGrid = new SendGridSettingsDto(SendGridSecret)
    });

    SenderDto sender = await _senderService.DeleteAsync(created.Sender.Id);
    Assert.Equal(created.Sender.Id, sender.Id);
    AssertRedactedSecret(sender.SendGrid?.ApiKey);
    Assert.Null(await _senderService.ReadAsync(created.Sender.Id));

    Sender? remaining = await _senderRepository.LoadAsync(_sender.Id);
    Assert.NotNull(remaining);
    Assert.True(remaining.IsDefault);
  }

  [Fact(DisplayName = "It should return the correct sender when found by id.")]
  public async Task Given_Id_When_Read_Then_Found()
  {
    SenderDto? sender = await _senderService.ReadAsync(_sender.EntityId);
    Assert.NotNull(sender);
    Assert.Equal(_sender.EntityId, sender.Id);
    Assert.Equal(SenderKind.Email, sender.Kind);
    Assert.True(sender.IsDefault);
    Assert.Equal("noreply@example.com", sender.Email?.Address);
    Assert.Equal("No-Reply", sender.DisplayName);
    AssertRedactedSecret(sender.SendGrid?.ApiKey);
  }

  [Fact(DisplayName = "It should return the default sender when found by kind.")]
  public async Task Given_Kind_When_Read_Then_Found()
  {
    SenderDto? sender = await _senderService.ReadAsync(kind: SenderKind.Email);
    Assert.NotNull(sender);
    Assert.Equal(_sender.EntityId, sender.Id);
    Assert.True(sender.IsDefault);
    AssertRedactedSecret(sender.SendGrid?.ApiKey);
  }

  [Fact(DisplayName = "It should return null when sender was not found.")]
  public async Task Given_NotExist_When_Read_Then_NullReturned()
  {
    Assert.Null(await _senderService.ReadAsync(Guid.NewGuid()));
    Assert.Null(await _senderService.ReadAsync(kind: SenderKind.Phone));
  }

  [Fact(DisplayName = "It should return the correct search results.")]
  public async Task Given_Senders_When_Search_Then_CorrectResults()
  {
    Sender alpha = CreateEmailSender("alpha@example.com", "Alpha", isDefault: false);
    Sender beta = CreateEmailSender("beta@example.com", "Beta", isDefault: false);
    Sender phone = CreatePhoneSender(PhoneNumber, "CA");
    await _senderRepository.SaveAsync([alpha, beta, phone]);

    SearchSendersPayload payload = new()
    {
      Ids = [_sender.EntityId, alpha.EntityId, beta.EntityId, phone.EntityId],
      Search = new TextSearch(["noreply"], SearchMode.All),
      Kind = SenderKind.Email,
      Provider = SenderProvider.SendGrid,
      Sort = [new SortOption<SenderSort>(SenderSort.DisplayName, SortDirection.Ascending)],
      Offset = 0,
      Limit = 10
    };
    SearchResults<SenderDto> results = await _senderService.SearchAsync(payload);
    Assert.Equal(1, results.Total);
    SenderDto found = Assert.Single(results.Items);
    Assert.Equal(_sender.EntityId, found.Id);
    AssertRedactedSecret(found.SendGrid?.ApiKey);

    payload = new()
    {
      Ids = [alpha.EntityId, beta.EntityId, phone.EntityId],
      Kind = SenderKind.Email,
      Sort = [new SortOption<SenderSort>(SenderSort.DisplayName, SortDirection.Ascending)],
      Offset = 1,
      Limit = 1
    };
    results = await _senderService.SearchAsync(payload);
    Assert.Equal(2, results.Total);
    Assert.Equal(beta.EntityId, Assert.Single(results.Items).Id);
  }

  [Fact(DisplayName = "It should return an empty search result when no sender matches.")]
  public async Task Given_NoMatch_When_Search_Then_EmptyResults()
  {
    SearchResults<SenderDto> results = await _senderService.SearchAsync(new SearchSendersPayload
    {
      Search = new TextSearch(["zzzz"], SearchMode.All),
      Limit = 10
    });
    Assert.Equal(0, results.Total);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should throw TooManyResultsException when multiple senders were read.")]
  public async Task Given_MultipleResults_When_Read_Then_TooManyResultsException()
  {
    CreateOrReplaceSenderResult created = await _senderService.CreateOrReplaceAsync(new CreateOrReplaceSenderPayload
    {
      Email = new EmailPayload("support@example.com"),
      SendGrid = new SendGridSettingsDto(SendGridSecret)
    });

    TooManyResultsException<SenderDto> exception = await Assert.ThrowsAsync<TooManyResultsException<SenderDto>>(
      () => _senderService.ReadAsync(created.Sender.Id, SenderKind.Email));
    Assert.Equal(1, exception.Data["ExpectedCount"]);
    Assert.Equal(2, exception.Data["ActualCount"]);
  }

  [Fact(DisplayName = "It should not return a sender from another realm.")]
  public async Task Given_OtherRealmSender_When_Read_Then_NullReturned()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    Sender foreign = await SaveSenderInRealmAsync(otherRealm, "foreign@example.com");

    Assert.Null(await _senderService.ReadAsync(foreign.EntityId));

    SearchResults<SenderDto> results = await _senderService.SearchAsync(new SearchSendersPayload { Limit = 10 });
    Assert.DoesNotContain(results.Items, item => item.Id == foreign.EntityId);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when updating a sender from another realm.")]
  public async Task Given_OtherRealmSender_When_Update_Then_EntityNotFoundException()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    Sender foreign = await SaveSenderInRealmAsync(otherRealm, "foreign@example.com");

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _senderService.UpdateAsync(foreign.EntityId, new UpdateSenderPayload { DisplayName = new Optional<string>("Hijacked") }));

    await UseRealmAsync(otherRealm);
    Sender? persisted = await _senderRepository.LoadAsync(foreign.Id);
    Assert.NotNull(persisted);
    Assert.Equal("Foreign", persisted.DisplayName?.Value);
  }

  private Sender CreateEmailSender(string email, string displayName, bool isDefault)
  {
    Sender sender = new(
      SenderId.NewId(Context.RealmId),
      new Email(email),
      new SendGridSettings(_encryptionManager.Encrypt(SendGridSecret)),
      isDefault,
      Context.Timestamp,
      Context.Party);
    sender.Update(new Optional<DisplayName>(new DisplayName(displayName)), description: null, Context.Timestamp, Context.Party);
    return sender;
  }

  private Sender CreatePhoneSender(string number, string countryCode)
  {
    return new Sender(
      SenderId.NewId(Context.RealmId),
      new Phone(number, countryCode),
      new TwilioSettings("AC123", _encryptionManager.Encrypt(TwilioToken)),
      isDefault: true,
      Context.Timestamp,
      Context.Party);
  }

  private static void AssertRedactedSecret(string? secret)
  {
    Assert.Equal("<REDACTED>", secret);
  }

  private async Task AssertPersistedSendGridSecret(Guid id, string plaintext)
  {
    Sender? persisted = await _senderRepository.LoadAsync(new SenderId(Context.RealmId, id));
    Assert.NotNull(persisted);
    string stored = ((SendGridSettings)persisted.Settings).ApiKey;
    Assert.NotEqual(plaintext, stored);
    Assert.Equal(plaintext, _encryptionManager.Decrypt(stored));
  }

  private static void AssertActor(ActorDto actor)
  {
    Assert.Equal(ActorType.User, actor.Type);
    Assert.Equal("admin", actor.DisplayName);
  }

  private async Task<Realm> CreateRealmAsync(string uniqueSlug)
  {
    Realm realm = new(
      RealmId.NewId(),
      new Slug(uniqueSlug),
      new SigningKey(_encryptionManager.Encrypt(_tokenManager.GenerateSecret())),
      new UniqueNameSettings(),
      new PasswordSettings(),
      requireUniqueEmail: true,
      requireConfirmedAccount: true,
      Context.Timestamp,
      Context.Party);
    await _realmRepository.SaveAsync(realm);
    return realm;
  }

  private async Task<Sender> SaveSenderInRealmAsync(Realm realm, string email)
  {
    Realm original = Context.Realm!;
    await UseRealmAsync(realm);

    Sender sender = CreateEmailSender(email, "Foreign", isDefault: true);
    await _senderRepository.SaveAsync(sender);

    await UseRealmAsync(original);
    return sender;
  }

  private async Task UseRealmAsync(Realm realm)
  {
    Context.Realm = realm;
    ResolvedRealm? resolved = await _realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
  }
}
