using System.Text.Json;
using FluentValidation;
using Krakenar.Builders;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Templates;
using Krakenar.Core;
using Krakenar.Core.Contacts;
using Krakenar.Core.Encryption;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages;
using Krakenar.Core.Realms;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;
using Krakenar.EntityFrameworkCore;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Messages;

[Trait(Traits.Category, Categories.Integration)]
public class MessageIntegrationTests : IntegrationTests
{
  private const string SendGridSecret = "SG.secret";
  private const string PhoneNumber = "+15148454636";

  private readonly KrakenarContext _database;
  private readonly IEncryptionManager _encryptionManager;
  private readonly ILanguageRepository _languageRepository;
  private readonly IMessageRepository _messageRepository;
  private readonly IMessageService _messageService;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ISenderRepository _senderRepository;
  private readonly ISenderService _senderService;
  private readonly ITemplateRepository _templateRepository;
  private readonly ITemplateService _templateService;
  private readonly ITokenManager _tokenManager;
  private readonly IUserRepository _userRepository;

  private Language _language = null!;
  private Sender _sender = null!;
  private Template _template = null!;

  public MessageIntegrationTests()
  {
    _database = ServiceProvider.GetRequiredService<KrakenarContext>();
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _languageRepository = ServiceProvider.GetRequiredService<ILanguageRepository>();
    _messageRepository = ServiceProvider.GetRequiredService<IMessageRepository>();
    _messageService = ServiceProvider.GetRequiredService<IMessageService>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _senderRepository = ServiceProvider.GetRequiredService<ISenderRepository>();
    _senderService = ServiceProvider.GetRequiredService<ISenderService>();
    _templateRepository = ServiceProvider.GetRequiredService<ITemplateRepository>();
    _templateService = ServiceProvider.GetRequiredService<ITemplateService>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
    _userRepository = ServiceProvider.GetRequiredService<IUserRepository>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _language = new Language(LanguageId.NewId(Context.RealmId), new Locale("en"), isDefault: true, Context.Timestamp, Context.Party);
    _language.UpdateTranslations(
      new Dictionary<Identifier, TranslationValue?>
      {
        [new Identifier("welcome")] = new TranslationValue("Welcome")
      },
      Context.Timestamp,
      Context.Party);
    await _languageRepository.SaveAsync(_language);

    _sender = new Sender(
      SenderId.NewId(Context.RealmId),
      new Email("noreply@example.com"),
      new SendGridSettings(_encryptionManager.Encrypt(SendGridSecret)),
      isDefault: true,
      Context.Timestamp,
      Context.Party);
    _sender.Update(new Krakenar.Contracts.Optional<DisplayName>(new DisplayName("No-Reply")), description: null, Context.Timestamp, Context.Party);
    await _senderRepository.SaveAsync(_sender);

    _template = CreateTemplate("welcome", "Welcome", "welcome", TemplateContent.Html("Hello @Model.Variable(\"first_name\")!"));
    await _templateRepository.SaveAsync(_template);
  }

  [Fact(DisplayName = "It should send a pending message.")]
  public async Task Given_TemplateAndSender_When_Send_Then_PendingMessagePersisted()
  {
    SendMessagePayload payload = CreateSendPayload();

    SendMessageResult result = await _messageService.SendAsync(payload);
    Guid id = Assert.Single(result.Ids);

    MessageDto? message = await _messageService.ReadAsync(id);
    Assert.NotNull(message);
    Assert.Equal(id, message.Id);
    Assert.Equal(1, message.Version);
    Assert.Equal(_sender.EntityId, message.Sender.Id);
    Assert.True(message.Sender.IsDefault);
    Assert.Equal(SenderKind.Email, message.Sender.Kind);
    Assert.Equal("noreply@example.com", message.Sender.Email?.Address);
    Assert.Equal("No-Reply", message.Sender.DisplayName);
    Assert.Equal(_template.EntityId, message.Template.Id);
    Assert.Equal("welcome", message.Template.UniqueName);
    Assert.Equal("Welcome", message.Template.DisplayName);
    Assert.Equal("Welcome", message.Subject);
    Assert.Equal("text/html", message.Body.Type);
    Assert.Equal("Hello Ada!", message.Body.Text);
    Assert.Equal(MessageStatus.Pending, message.Status);
    Assert.Empty(message.ResultData);
    Assert.False(message.IsDemo);
    Assert.False(message.IsDryRun);
    Assert.Equal("en", message.ResolvedLocale.Code);
    Assert.Equal(Context.Timestamp.ToUniversalTime(), message.ScheduledOn, TimeSpan.FromSeconds(10));
    Assert.Equal(Context.Realm?.Id.ToGuid(), message.Realm?.Id);
    AssertActor(message.CreatedBy);

    RecipientDto recipient = Assert.Single(message.Recipients);
    Assert.Equal(RecipientType.To, recipient.Type);
    Assert.Equal("ada@example.com", recipient.Email?.Address);
    Assert.Equal("Ada", recipient.DisplayName);

    Assert.Single(message.Variables);
    Assert.Equal("Ada", message.Variables["first_name"]);

    Message? persisted = await _messageRepository.LoadAsync(new MessageId(Context.RealmId, id));
    Assert.NotNull(persisted);
    Assert.Equal(MessageStatus.Pending, persisted.Status);
    Assert.NotEqual("Hello Ada!", persisted.Body.Text);
    Assert.Equal("Hello Ada!", _encryptionManager.Decrypt(persisted.Body.Text));
    Assert.Equal("Ada", _encryptionManager.Decrypt(persisted.Variables[new Identifier("first_name")].Value));
  }

  [Fact(DisplayName = "It should send a message to a user recipient.")]
  public async Task Given_UserRecipient_When_Send_Then_UserSnapshotPersisted()
  {
    User user = CreateUser("ada", "ada@example.com");
    await _userRepository.SaveAsync(user);

    SendMessagePayload payload = new(_sender.EntityId.ToString(), _template.UniqueName.Value)
    {
      Recipients = [new RecipientPayload(user.EntityId)],
      Variables = { ["first_name"] = "Ada" }
    };

    SendMessageResult result = await _messageService.SendAsync(payload);
    MessageDto? message = await _messageService.ReadAsync(Assert.Single(result.Ids));
    Assert.NotNull(message);

    RecipientDto recipient = Assert.Single(message.Recipients);
    Assert.Equal(user.EntityId, recipient.UserId);
    Assert.Equal("ada@example.com", recipient.Email?.Address);
    Assert.Equal("ada", recipient.DisplayName);
    Assert.Equal("Hello Ada!", message.Body.Text);
  }

  [Fact(DisplayName = "It should send a demo dry-run message.")]
  public async Task Given_DemoDryRun_When_Send_Then_FlagsPersisted()
  {
    SendMessagePayload payload = CreateSendPayload();
    payload.IsDemo = true;
    payload.IsDryRun = true;

    SendMessageResult result = await _messageService.SendAsync(payload);
    MessageDto? message = await _messageService.ReadAsync(Assert.Single(result.Ids));
    Assert.NotNull(message);
    Assert.True(message.IsDemo);
    Assert.True(message.IsDryRun);
    Assert.Equal(MessageStatus.Pending, message.Status);
  }

  [Fact(DisplayName = "It should hide body and variables when searching messages.")]
  public async Task Given_Message_When_Search_Then_BodyAndVariablesCleared()
  {
    SendMessageResult result = await _messageService.SendAsync(CreateSendPayload());
    Guid id = Assert.Single(result.Ids);

    SearchResults<MessageDto> results = await _messageService.SearchAsync(new SearchMessagesPayload
    {
      Ids = [id],
      Search = new TextSearch(["Welcome"], SearchMode.All),
      SenderId = _sender.EntityId,
      TemplateId = _template.EntityId,
      IsDemo = false,
      Status = MessageStatus.Pending,
      Sort = [new SortOption<MessageSort>(MessageSort.CreatedOn, SortDirection.Descending)],
      Limit = 10
    });

    Assert.Equal(1, results.Total);
    MessageDto message = Assert.Single(results.Items);
    Assert.Equal(id, message.Id);
    Assert.Equal("Welcome", message.Subject);
    Assert.Equal(string.Empty, message.Body.Text);
    Assert.Empty(message.Variables);
    Assert.Empty(message.ResultData);
  }

  [Fact(DisplayName = "It should persist the processing status.")]
  public async Task Given_PendingMessage_When_Process_Then_ProcessingPersisted()
  {
    SendMessageResult result = await _messageService.SendAsync(CreateSendPayload());
    Guid id = Assert.Single(result.Ids);

    Message persisted = await LoadMessageAsync(id);
    persisted.Process();
    await _messageRepository.SaveAsync(persisted);

    MessageDto? message = await _messageService.ReadAsync(id);
    Assert.NotNull(message);
    Assert.Equal(MessageStatus.Processing, message.Status);
    Assert.Empty(message.ResultData);

    MessageEntity entity = await LoadEntityAsync(id);
    Assert.Equal(MessageStatus.Processing, entity.Status);
    Assert.Null(entity.ResultData);
  }

  [Fact(DisplayName = "It should persist result data when a message succeeds.")]
  public async Task Given_ProcessingMessage_When_Succeed_Then_ResultDataPersisted()
  {
    SendMessageResult result = await _messageService.SendAsync(CreateSendPayload());
    Guid id = Assert.Single(result.Ids);

    Message persisted = await LoadMessageAsync(id);
    persisted.Process();
    await _messageRepository.SaveAsync(persisted);

    persisted = await LoadMessageAsync(id);
    persisted.Succeed(new Dictionary<string, string> { ["id"] = "sg-1", ["provider"] = "sendgrid" });
    await _messageRepository.SaveAsync(persisted);

    MessageDto? message = await _messageService.ReadAsync(id);
    Assert.NotNull(message);
    Assert.Equal(MessageStatus.Succeeded, message.Status);
    Assert.Equal("sg-1", message.ResultData["id"]);
    Assert.Equal("sendgrid", message.ResultData["provider"]);

    SearchResults<MessageDto> results = await _messageService.SearchAsync(new SearchMessagesPayload
    {
      Ids = [id],
      Status = MessageStatus.Succeeded,
      Limit = 10
    });
    MessageDto searched = Assert.Single(results.Items);
    Assert.Equal("sg-1", searched.ResultData["id"]);
    Assert.Equal("sendgrid", searched.ResultData["provider"]);

    MessageEntity entity = await LoadEntityAsync(id);
    Assert.Equal(MessageStatus.Succeeded, entity.Status);
    Assert.NotNull(entity.ResultData);
    Dictionary<string, string> stored = Assert.IsType<Dictionary<string, string>>(
      JsonSerializer.Deserialize<Dictionary<string, string>>(entity.ResultData));
    Assert.Equal("sg-1", stored["id"]);
    Assert.Equal("sendgrid", stored["provider"]);
  }

  [Fact(DisplayName = "It should persist result data when a message fails.")]
  public async Task Given_ProcessingMessage_When_Fail_Then_ResultDataPersisted()
  {
    SendMessageResult result = await _messageService.SendAsync(CreateSendPayload());
    Guid id = Assert.Single(result.Ids);

    Message persisted = await LoadMessageAsync(id);
    persisted.Process();
    await _messageRepository.SaveAsync(persisted);

    persisted = await LoadMessageAsync(id);
    persisted.Fail(new Dictionary<string, string> { ["code"] = "550" });
    await _messageRepository.SaveAsync(persisted);

    MessageDto? message = await _messageService.ReadAsync(id);
    Assert.NotNull(message);
    Assert.Equal(MessageStatus.Failed, message.Status);
    Assert.Equal("550", message.ResultData["code"]);

    MessageEntity entity = await LoadEntityAsync(id);
    Assert.Equal(MessageStatus.Failed, entity.Status);
    Assert.NotNull(entity.ResultData);
    Dictionary<string, string> stored = Assert.IsType<Dictionary<string, string>>(
      JsonSerializer.Deserialize<Dictionary<string, string>>(entity.ResultData));
    Assert.Equal("550", stored["code"]);
  }

  [Fact(DisplayName = "It should persist an empty result data payload as null.")]
  public async Task Given_ProcessingMessage_When_SucceedWithoutData_Then_ResultDataEmpty()
  {
    SendMessageResult result = await _messageService.SendAsync(CreateSendPayload());
    Guid id = Assert.Single(result.Ids);

    Message persisted = await LoadMessageAsync(id);
    persisted.Process();
    await _messageRepository.SaveAsync(persisted);

    persisted = await LoadMessageAsync(id);
    persisted.Succeed();
    await _messageRepository.SaveAsync(persisted);

    MessageDto? message = await _messageService.ReadAsync(id);
    Assert.NotNull(message);
    Assert.Equal(MessageStatus.Succeeded, message.Status);
    Assert.Empty(message.ResultData);

    MessageEntity entity = await LoadEntityAsync(id);
    Assert.Null(entity.ResultData);
  }

  [Fact(DisplayName = "It should search messages by user recipient.")]
  public async Task Given_UserRecipient_When_Search_Then_CorrectResults()
  {
    User user = CreateUser("ada", "ada@example.com");
    await _userRepository.SaveAsync(user);

    SendMessageResult result = await _messageService.SendAsync(new SendMessagePayload(_sender.EntityId.ToString(), _template.EntityId.ToString())
    {
      Recipients = [new RecipientPayload(user.EntityId)],
      Variables = { ["first_name"] = "Ada" }
    });
    Guid id = Assert.Single(result.Ids);

    SearchResults<MessageDto> results = await _messageService.SearchAsync(new SearchMessagesPayload
    {
      UserId = user.EntityId,
      Limit = 10
    });
    Assert.Equal(1, results.Total);
    Assert.Equal(id, Assert.Single(results.Items).Id);
  }

  [Fact(DisplayName = "It should return an empty search result when no message matches.")]
  public async Task Given_NoMatch_When_Search_Then_EmptyResults()
  {
    await _messageService.SendAsync(CreateSendPayload());

    SearchResults<MessageDto> results = await _messageService.SearchAsync(new SearchMessagesPayload
    {
      Search = new TextSearch(["zzzz"], SearchMode.All),
      Limit = 10
    });
    Assert.Equal(0, results.Total);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should cancel a pending message.")]
  public async Task Given_PendingMessage_When_Cancel_Then_Cancelled()
  {
    SendMessageResult result = await _messageService.SendAsync(CreateSendPayload());
    Guid id = Assert.Single(result.Ids);

    MessageDto cancelled = await _messageService.CancelAsync(id);
    Assert.Equal(id, cancelled.Id);

    MessageDto? message = await _messageService.ReadAsync(id);
    Assert.NotNull(message);
    Assert.Equal(MessageStatus.Cancelled, message.Status);
    Assert.Equal("Hello Ada!", message.Body.Text);

    Message? persisted = await _messageRepository.LoadAsync(new MessageId(Context.RealmId, id));
    Assert.NotNull(persisted);
    Assert.Equal(MessageStatus.Cancelled, persisted.Status);
  }

  [Fact(DisplayName = "It should keep the template snapshot after the template is deleted.")]
  public async Task Given_SentMessage_When_TemplateDeleted_Then_SnapshotRemains()
  {
    SendMessageResult result = await _messageService.SendAsync(CreateSendPayload());
    Guid id = Assert.Single(result.Ids);

    await _templateService.DeleteAsync(_template.EntityId);

    MessageDto? message = await _messageService.ReadAsync(id);
    Assert.NotNull(message);
    Assert.Null(message.Template.Id);
    Assert.Equal("welcome", message.Template.UniqueName);
    Assert.Equal("Welcome", message.Template.DisplayName);
    Assert.Equal("Hello Ada!", message.Body.Text);

    SearchResults<MessageDto> results = await _messageService.SearchAsync(new SearchMessagesPayload
    {
      TemplateId = _template.EntityId,
      Limit = 10
    });
    Assert.Equal(0, results.Total);
  }

  [Fact(DisplayName = "It should keep the sender snapshot after the sender is deleted.")]
  public async Task Given_SentMessage_When_SenderDeleted_Then_SnapshotRemains()
  {
    SendMessageResult result = await _messageService.SendAsync(CreateSendPayload());
    Guid id = Assert.Single(result.Ids);

    await _senderService.DeleteAsync(_sender.EntityId);

    MessageDto? message = await _messageService.ReadAsync(id);
    Assert.NotNull(message);
    Assert.Null(message.Sender.Id);
    Assert.Equal("noreply@example.com", message.Sender.Email?.Address);
    Assert.Equal("No-Reply", message.Sender.DisplayName);
    Assert.Equal(SenderKind.Email, message.Sender.Kind);
  }

  [Fact(DisplayName = "It should return null when message was not found.")]
  public async Task Given_NotExist_When_Read_Then_NullReturned()
  {
    Assert.Null(await _messageService.ReadAsync(Guid.NewGuid()));
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the template is missing.")]
  public async Task Given_MissingTemplate_When_Send_Then_EntityNotFoundException()
  {
    SendMessagePayload payload = CreateSendPayload();
    payload.Template = "missing";

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(() => _messageService.SendAsync(payload));
    Assert.Equal(Context.RealmId?.ToGuid(), exception.Data["RealmId"]);
    Assert.Equal(Template.EntityType, exception.Data["EntityType"]);
    Assert.Equal("missing", exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(payload.Template), exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the sender is missing.")]
  public async Task Given_MissingSender_When_Send_Then_EntityNotFoundException()
  {
    SendMessagePayload payload = CreateSendPayload();
    payload.Sender = Guid.NewGuid().ToString();

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(() => _messageService.SendAsync(payload));
    Assert.Equal(Sender.EntityType, exception.Data["EntityType"]);
    Assert.Equal(payload.Sender, exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(payload.Sender), exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the user recipient is missing.")]
  public async Task Given_MissingUser_When_Send_Then_EntityNotFoundException()
  {
    Guid userId = Guid.NewGuid();
    SendMessagePayload payload = new(_sender.EntityId.ToString(), _template.UniqueName.Value)
    {
      Recipients = [new RecipientPayload(userId)]
    };

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(() => _messageService.SendAsync(payload));
    Assert.Equal(User.EntityType, exception.Data["EntityType"]);
    Assert.Equal(userId.ToString(), exception.Data["AttemptedValue"]);
  }

  [Fact(DisplayName = "It should throw ValidationException when a user recipient has no email or phone.")]
  public async Task Given_UserWithoutContact_When_Send_Then_ValidationException()
  {
    User user = new(UserId.NewId(Context.RealmId), new UniqueName(Context.UniqueNameSettings, "grace"), createdOn: Context.Timestamp, party: Context.Party);
    await _userRepository.SaveAsync(user);

    SendMessagePayload payload = new(_sender.EntityId.ToString(), _template.UniqueName.Value)
    {
      Recipients = [new RecipientPayload(user.EntityId)]
    };

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(() => _messageService.SendAsync(payload));
    Assert.Contains(exception.Errors, error => error.ErrorMessage.Contains("Email") && error.ErrorMessage.Contains("Phone"));
  }

  [Fact(DisplayName = "It should send a pending SMS when a phone sender uses a plain text template.")]
  public async Task Given_PhoneSenderAndPlainTemplate_When_Send_Then_PendingMessagePersisted()
  {
    Sender phoneSender = new(
      SenderId.NewId(Context.RealmId),
      new Phone(PhoneNumber, "CA"),
      new TwilioSettings("AC123", _encryptionManager.Encrypt("twilio-token")),
      isDefault: true,
      Context.Timestamp,
      Context.Party);
    await _senderRepository.SaveAsync(phoneSender);

    Template plainTemplate = CreateTemplate("sms", "SMS", "Code", TemplateContent.PlainText("Hello @Model.Variable(\"first_name\")!"));
    await _templateRepository.SaveAsync(plainTemplate);

    SendMessagePayload payload = new(phoneSender.EntityId.ToString(), plainTemplate.UniqueName.Value)
    {
      Recipients = [new RecipientPayload(new PhonePayload(PhoneNumber, "CA"), "Ada")],
      Variables = { ["first_name"] = "Ada" }
    };

    SendMessageResult result = await _messageService.SendAsync(payload);
    Guid id = Assert.Single(result.Ids);

    MessageDto? message = await _messageService.ReadAsync(id);
    Assert.NotNull(message);
    Assert.Equal(SenderKind.Phone, message.Sender.Kind);
    Assert.Equal("text/plain", message.Body.Type);
    Assert.Equal("Hello Ada!", message.Body.Text);
    Assert.Equal(MessageStatus.Pending, message.Status);

    RecipientDto recipient = Assert.Single(message.Recipients);
    Assert.Equal(PhoneNumber, recipient.Phone?.Number);
  }

  [Fact(DisplayName = "It should throw IncompatibleSenderKindException when a phone sender uses an HTML template.")]
  public async Task Given_PhoneSenderAndHtmlTemplate_When_Send_Then_IncompatibleSenderKindException()
  {
    Sender phoneSender = new(
      SenderId.NewId(Context.RealmId),
      new Phone(PhoneNumber, "CA"),
      new TwilioSettings("AC123", _encryptionManager.Encrypt("twilio-token")),
      isDefault: true,
      Context.Timestamp,
      Context.Party);
    await _senderRepository.SaveAsync(phoneSender);

    SendMessagePayload payload = new(phoneSender.EntityId.ToString(), _template.UniqueName.Value)
    {
      Recipients = [new RecipientPayload(new PhonePayload(PhoneNumber, "CA"), "Ada")],
      Variables = { ["first_name"] = "Ada" }
    };

    IncompatibleSenderKindException exception = await Assert.ThrowsAsync<IncompatibleSenderKindException>(() => _messageService.SendAsync(payload));
    Assert.Equal(SenderKind.Phone, exception.Data["SenderKind"]);
    Assert.Equal("text/html", exception.Data["ContentType"]);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when cancelling a message from another realm.")]
  public async Task Given_OtherRealmMessage_When_Cancel_Then_EntityNotFoundException()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    Guid foreignId = await SendMessageInRealmAsync(otherRealm);

    await Assert.ThrowsAsync<EntityNotFoundException>(() => _messageService.CancelAsync(foreignId));
    Assert.Null(await _messageService.ReadAsync(foreignId));
  }

  [Fact(DisplayName = "It should not return a message from another realm.")]
  public async Task Given_OtherRealmMessage_When_Read_Then_NullReturned()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    Guid foreignId = await SendMessageInRealmAsync(otherRealm);

    Assert.Null(await _messageService.ReadAsync(foreignId));

    SearchResults<MessageDto> results = await _messageService.SearchAsync(new SearchMessagesPayload { Limit = 10 });
    Assert.DoesNotContain(results.Items, item => item.Id == foreignId);
  }

  private async Task<Message> LoadMessageAsync(Guid id)
  {
    Message? message = await _messageRepository.LoadAsync(new MessageId(Context.RealmId, id));
    Assert.NotNull(message);
    return message;
  }

  private async Task<MessageEntity> LoadEntityAsync(Guid id)
  {
    MessageEntity? entity = await _database.Messages.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
    Assert.NotNull(entity);
    return entity;
  }

  private SendMessagePayload CreateSendPayload() => new("Email", "welcome")
  {
    Recipients = [new RecipientPayload(new EmailPayload("ada@example.com"), "Ada")],
    Variables = { ["first_name"] = "Ada" }
  };

  private Template CreateTemplate(string uniqueName, string displayName, string subject, TemplateContent content)
  {
    Template template = new(
      TemplateId.NewId(Context.RealmId),
      new UniqueName(Context.UniqueNameSettings, uniqueName),
      content,
      Context.Timestamp,
      Context.Party);
    template.Update(
      new Krakenar.Contracts.Optional<DisplayName>(new DisplayName(displayName)),
      description: null,
      new Krakenar.Contracts.Optional<TemplateSubject>(new TemplateSubject(subject)),
      content: null,
      Context.Timestamp,
      Context.Party);
    return template;
  }

  private User CreateUser(string uniqueName, string email)
  {
    return new UserBuilder()
      .WithRealm(Context.Realm)
      .WithUniqueName(uniqueName)
      .WithEmail(new EmailPayload(email, isVerified: true))
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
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

  private async Task<Guid> SendMessageInRealmAsync(Realm realm)
  {
    Realm original = Context.Realm!;
    await UseRealmAsync(realm);

    Language language = new(LanguageId.NewId(Context.RealmId), new Locale("en"), isDefault: true, Context.Timestamp, Context.Party);
    await _languageRepository.SaveAsync(language);

    Sender sender = new(
      SenderId.NewId(Context.RealmId),
      new Email("foreign@example.com"),
      new SendGridSettings(_encryptionManager.Encrypt(SendGridSecret)),
      isDefault: true,
      Context.Timestamp,
      Context.Party);
    await _senderRepository.SaveAsync(sender);

    Template template = CreateTemplate("foreign", "Foreign", "Foreign", TemplateContent.Html("Hello"));
    await _templateRepository.SaveAsync(template);

    SendMessageResult result = await _messageService.SendAsync(new SendMessagePayload("Email", "foreign")
    {
      Recipients = [new RecipientPayload(new EmailPayload("foreign.user@example.com"), "Foreign")]
    });

    await UseRealmAsync(original);
    return Assert.Single(result.Ids);
  }

  private async Task UseRealmAsync(Realm realm)
  {
    Context.Realm = realm;
    ResolvedRealm? resolved = await _realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
  }
}
