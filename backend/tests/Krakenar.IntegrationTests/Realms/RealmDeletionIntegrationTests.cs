using Krakenar.Builders;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Realms;
using Krakenar.Core;
using Krakenar.Core.ApiKeys;
using Krakenar.Core.Contacts;
using Krakenar.Core.Contents;
using Krakenar.Core.Encryption;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages;
using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using Krakenar.Core.Sessions;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;
using Krakenar.EntityFrameworkCore;
using Krakenar.EntityFrameworkCore.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Realms;

[Trait(Traits.Category, Categories.Integration)]
public class RealmDeletionIntegrationTests : IntegrationTests
{
  private const string SendGridSecret = "SG.secret";

  private readonly IApiKeyRepository _apiKeyRepository;
  private readonly IContentService _contentService;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly KrakenarContext _database;
  private readonly IEncryptionManager _encryptionManager;
  private readonly IFieldTypeRepository _fieldTypeRepository;
  private readonly ILanguageRepository _languageRepository;
  private readonly IMessageService _messageService;
  private readonly IOneTimePasswordRepository _oneTimePasswordRepository;
  private readonly IPasswordManager _passwordManager;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly IRealmService _realmService;
  private readonly IRoleRepository _roleRepository;
  private readonly ISenderRepository _senderRepository;
  private readonly ISessionRepository _sessionRepository;
  private readonly ITemplateRepository _templateRepository;
  private readonly ITokenManager _tokenManager;
  private readonly IUserRepository _userRepository;

  private Realm _realm = null!;

  public RealmDeletionIntegrationTests()
  {
    _apiKeyRepository = ServiceProvider.GetRequiredService<IApiKeyRepository>();
    _contentService = ServiceProvider.GetRequiredService<IContentService>();
    _contentTypeRepository = ServiceProvider.GetRequiredService<IContentTypeRepository>();
    _database = ServiceProvider.GetRequiredService<KrakenarContext>();
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _fieldTypeRepository = ServiceProvider.GetRequiredService<IFieldTypeRepository>();
    _languageRepository = ServiceProvider.GetRequiredService<ILanguageRepository>();
    _messageService = ServiceProvider.GetRequiredService<IMessageService>();
    _oneTimePasswordRepository = ServiceProvider.GetRequiredService<IOneTimePasswordRepository>();
    _passwordManager = ServiceProvider.GetRequiredService<IPasswordManager>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _realmService = ServiceProvider.GetRequiredService<IRealmService>();
    _roleRepository = ServiceProvider.GetRequiredService<IRoleRepository>();
    _senderRepository = ServiceProvider.GetRequiredService<ISenderRepository>();
    _sessionRepository = ServiceProvider.GetRequiredService<ISessionRepository>();
    _templateRepository = ServiceProvider.GetRequiredService<ITemplateRepository>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
    _userRepository = ServiceProvider.GetRequiredService<IUserRepository>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _realm = Context.Realm!;
    await UsePlatformAsync();
  }

  [Fact(DisplayName = "It should delete a populated realm and clean up every related row.")]
  public async Task Given_PopulatedRealm_When_Delete_Then_DeletedAndRelatedDataRemoved()
  {
    RealmSeed target = await PopulateRealmAsync(_realm, "ada", "ada@example.com");
    Realm otherRealm = await CreateRealmAsync("other");
    RealmSeed other = await PopulateRealmAsync(otherRealm, "grace", "grace@example.com");

    await AssertPopulatedAsync(target);
    await AssertPopulatedAsync(other);

    _database.ChangeTracker.Clear();
    await UsePlatformAsync();
    RealmDto deleted = await _realmService.DeleteAsync(_realm.Id.ToGuid());
    Assert.Equal(_realm.Id.ToGuid(), deleted.Id);
    Assert.Equal(_realm.UniqueSlug.Value, deleted.UniqueSlug);
    Assert.Equal(DateTime.UtcNow, deleted.UpdatedOn, TimeSpan.FromSeconds(10));
    AssertActor(deleted.UpdatedBy);

    Assert.Null(await _realmService.ReadAsync(_realm.Id.ToGuid()));
    Assert.Null(await _realmRepository.LoadAsync(_realm.UniqueSlug.Value));
    Assert.Empty(await _database.Realms.AsNoTracking().Where(x => x.RealmId == target.RowId).ToArrayAsync());

    await AssertRealmRemovedAsync(target);
    await AssertActorsSoftDeletedAsync(target);
    await AssertPopulatedAsync(other);
    await AssertPlatformIntactAsync();
  }

  private async Task<RealmSeed> PopulateRealmAsync(Realm realm, string uniqueName, string email)
  {
    await UseRealmAsync(realm);

    Language english = new(LanguageId.NewId(Context.RealmId), new Locale("en"), isDefault: true, Context.Timestamp, Context.Party);
    Language french = new(LanguageId.NewId(Context.RealmId), new Locale("fr"), isDefault: false, Context.Timestamp, Context.Party);
    english.UpdateTranslations(
      new Dictionary<Identifier, TranslationValue?> { [new Identifier("welcome")] = new TranslationValue("Welcome") },
      Context.Timestamp,
      Context.Party);
    await _languageRepository.SaveAsync([english, french]);

    FieldType fieldType = new(
      FieldTypeId.NewId(Context.RealmId),
      new UniqueName(Context.UniqueNameSettings, "string"),
      new StringSettings(minimumLength: 1, maximumLength: 100),
      Context.Timestamp,
      Context.Party);
    await _fieldTypeRepository.SaveAsync(fieldType);

    FieldDefinition title = CreateField(fieldType.Id, "Title", isInvariant: true, isRequired: true, isIndexed: true, isUnique: true);
    FieldDefinition sku = CreateField(fieldType.Id, "Sku", isInvariant: false, isIndexed: true, isUnique: true);
    FieldDefinition body = CreateField(fieldType.Id, "Body", isInvariant: false, isIndexed: true);
    ContentType contentType = new ContentTypeBuilder()
      .WithRealm(Context.Realm!)
      .WithUniqueName("article")
      .WithIsInvariant(false)
      .WithDisplayName("Article")
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    contentType.SetField(title, Context.Timestamp, Context.Party);
    contentType.SetField(sku, Context.Timestamp, Context.Party);
    contentType.SetField(body, Context.Timestamp, Context.Party);
    await _contentTypeRepository.SaveAsync(contentType);

    ContentDto content = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(contentType.UniqueName.Value, "clean-architecture")
    {
      DisplayName = "Clean Architecture",
      FieldValues = { [title.UniqueName.Value] = "Clean Architecture" }
    })).Content;
    await _contentService.SaveLocaleAsync(content.Id, english.Locale.Code, new SaveContentLocalePayload("clean-architecture")
    {
      DisplayName = "Clean Architecture",
      FieldValues =
      {
        [sku.UniqueName.Value] = "SKU-EN",
        [body.UniqueName.Value] = "English body."
      }
    });
    await _contentService.SaveLocaleAsync(content.Id, french.Locale.Code, new SaveContentLocalePayload("architecture-propre")
    {
      DisplayName = "Architecture propre",
      FieldValues =
      {
        [sku.UniqueName.Value] = "SKU-FR",
        [body.UniqueName.Value] = "Corps français."
      }
    });
    await _contentService.PublishAsync(content.Id);
    await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(contentType.UniqueName.Value, "clean-architecture-v2")
    {
      DisplayName = "Clean Architecture v2",
      FieldValues = { [title.UniqueName.Value] = "Clean Architecture v2" }
    }, content.Id);
    await _contentService.SaveLocaleAsync(content.Id, english.Locale.Code, new SaveContentLocalePayload("clean-architecture-v2")
    {
      DisplayName = "Clean Architecture v2",
      FieldValues =
      {
        [sku.UniqueName.Value] = "SKU-EN-2",
        [body.UniqueName.Value] = "Updated English body."
      }
    });

    Role role = new RoleBuilder()
      .WithRealm(Context.Realm)
      .WithUniqueName("reader")
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _roleRepository.SaveAsync(role);

    User user = new UserBuilder()
      .WithRealm(Context.Realm)
      .WithUniqueName(uniqueName)
      .WithEmail(new EmailPayload(email, isVerified: true))
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    user.SetPassword(_passwordManager.ValidateAndHash("P@s$W0rD"), Context.Timestamp, Context.Party);
    user.SetIdentifier(new Identifier("employee_id"), new CustomIdentifierValue("E-100"), Context.Timestamp, Context.Party);
    user.Assign(role, Context.Timestamp, Context.Party);
    await _userRepository.SaveAsync(user);

    Password secret = _passwordManager.GenerateBase64(XApiKey.SecretLength, out _);
    ApiKey apiKey = new(ApiKeyId.NewId(Context.RealmId), secret, new DisplayName("Integration key"), Context.Timestamp, Context.Party);
    apiKey.Assign(role, Context.Timestamp, Context.Party);
    await _apiKeyRepository.SaveAsync(apiKey);

    Session session = new SessionBuilder()
      .WithUser(user)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _sessionRepository.SaveAsync(session);

    OneTimePassword oneTimePassword = new(
      OneTimePasswordId.NewId(Context.RealmId),
      _passwordManager.Hash("123456"),
      user,
      DateTime.UtcNow.AddMinutes(10),
      maximumAttempts: 3,
      createdOn: Context.Timestamp,
      party: Context.Party);
    await _oneTimePasswordRepository.SaveAsync(oneTimePassword);

    Sender sender = new(
      SenderId.NewId(Context.RealmId),
      new Email("noreply@example.com"),
      new SendGridSettings(_encryptionManager.Encrypt(SendGridSecret)),
      isDefault: true,
      Context.Timestamp,
      Context.Party);
    await _senderRepository.SaveAsync(sender);

    Template template = new(
      TemplateId.NewId(Context.RealmId),
      new UniqueName(Context.UniqueNameSettings, "welcome"),
      TemplateContent.Html("Hello @Model.Variable(\"first_name\")!"),
      Context.Timestamp,
      Context.Party);
    await _templateRepository.SaveAsync(template);

    SendMessageResult sent = await _messageService.SendAsync(new SendMessagePayload(sender.EntityId.ToString(), template.UniqueName.Value)
    {
      Recipients = [new RecipientPayload(user.EntityId)],
      Variables = { ["first_name"] = "Ada" }
    });
    Guid messageId = Assert.Single(sent.Ids);

    int rowId = Context.RealmRowId!.Value;
    ContentEntity persistedContent = await _database.Contents.AsNoTracking().SingleAsync(x => x.RealmId == rowId && x.Id == content.Id);
    ContentTypeEntity persistedType = await _database.ContentTypes.AsNoTracking().SingleAsync(x => x.RealmId == rowId && x.Id == contentType.EntityId);
    UserEntity persistedUser = await _database.Users.AsNoTracking().SingleAsync(x => x.RealmId == rowId && x.Id == user.EntityId);
    ApiKeyEntity persistedApiKey = await _database.ApiKeys.AsNoTracking().SingleAsync(x => x.RealmId == rowId && x.Id == apiKey.EntityId);
    MessageEntity persistedMessage = await _database.Messages.AsNoTracking().SingleAsync(x => x.RealmId == rowId && x.Id == messageId);

    return new RealmSeed(
      realm,
      rowId,
      persistedContent.ContentId,
      persistedType.ContentTypeId,
      persistedUser.UserId,
      persistedApiKey.ApiKeyId,
      persistedMessage.MessageId,
      user.Id.Value,
      apiKey.Id.Value);
  }

  private async Task AssertPopulatedAsync(RealmSeed seed)
  {
    Assert.NotEmpty(await _database.Languages.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.NotEmpty(await _database.FieldTypes.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.NotEmpty(await _database.ContentTypes.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.NotEmpty(await _database.FieldDefinitions.AsNoTracking().Where(x => x.ContentTypeId == seed.ContentTypeId).ToArrayAsync());
    Assert.NotEmpty(await _database.Contents.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());

    ContentLocaleEntity[] locales = await _database.ContentLocales.AsNoTracking()
      .Where(x => x.ContentId == seed.ContentId)
      .ToArrayAsync();
    Assert.Equal(3, locales.Length);
    Assert.Contains(locales, x => x.LanguageId is null);
    Assert.Contains(locales, x => x.LanguageId is not null);

    PublishedContentEntity[] published = await _database.PublishedContents.AsNoTracking()
      .Where(x => x.ContentId == seed.ContentId)
      .ToArrayAsync();
    Assert.Equal(3, published.Length);

    FieldIndexEntity[] fieldIndices = await _database.FieldIndex.AsNoTracking()
      .Where(x => x.RealmId == seed.RowId)
      .ToArrayAsync();
    Assert.Contains(fieldIndices, x => x.Status == ContentStatus.Latest);
    Assert.Contains(fieldIndices, x => x.Status == ContentStatus.Published);
    Assert.Contains(fieldIndices, x => x.Status == ContentStatus.Latest && x.String == "Clean Architecture v2");
    Assert.Contains(fieldIndices, x => x.Status == ContentStatus.Published && x.String == "Clean Architecture");
    Assert.Contains(fieldIndices, x => x.Status == ContentStatus.Latest && x.String == "SKU-EN-2");
    Assert.Contains(fieldIndices, x => x.Status == ContentStatus.Published && x.String == "SKU-EN");

    UniqueIndexEntity[] uniqueIndices = await _database.UniqueIndex.AsNoTracking()
      .Where(x => x.RealmId == seed.RowId)
      .ToArrayAsync();
    Assert.Contains(uniqueIndices, x => x.Status == ContentStatus.Latest);
    Assert.Contains(uniqueIndices, x => x.Status == ContentStatus.Published);
    Assert.Contains(uniqueIndices, x => x.Status == ContentStatus.Latest && x.Value == "Clean Architecture v2");
    Assert.Contains(uniqueIndices, x => x.Status == ContentStatus.Published && x.Value == "Clean Architecture");
    Assert.Contains(uniqueIndices, x => x.Status == ContentStatus.Latest && x.Value == "SKU-EN-2");
    Assert.Contains(uniqueIndices, x => x.Status == ContentStatus.Published && x.Value == "SKU-EN");

    Assert.NotEmpty(await _database.Roles.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.NotEmpty(await _database.Users.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.NotEmpty(await _database.UserIdentifiers.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.NotEmpty(await _database.UserRoles.AsNoTracking().Where(x => x.UserId == seed.UserId).ToArrayAsync());
    Assert.NotEmpty(await _database.ApiKeys.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.NotEmpty(await _database.ApiKeyRoles.AsNoTracking().Where(x => x.ApiKeyId == seed.ApiKeyId).ToArrayAsync());
    Assert.NotEmpty(await _database.Sessions.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.NotEmpty(await _database.OneTimePasswords.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.NotEmpty(await _database.Senders.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.NotEmpty(await _database.Templates.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.NotEmpty(await _database.Messages.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.NotEmpty(await _database.Recipients.AsNoTracking().Where(x => x.MessageId == seed.MessageId).ToArrayAsync());

    ActorEntity userActor = await _database.Actors.AsNoTracking().SingleAsync(x => x.Key == seed.UserActorKey);
    Assert.Equal(seed.RowId, userActor.RealmId);
    Assert.False(userActor.IsDeleted);
    Assert.Equal(ActorType.User, userActor.Type);

    ActorEntity apiKeyActor = await _database.Actors.AsNoTracking().SingleAsync(x => x.Key == seed.ApiKeyActorKey);
    Assert.Equal(seed.RowId, apiKeyActor.RealmId);
    Assert.False(apiKeyActor.IsDeleted);
    Assert.Equal(ActorType.ApiKey, apiKeyActor.Type);
  }

  private async Task AssertRealmRemovedAsync(RealmSeed seed)
  {
    Assert.Empty(await _database.Languages.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.Empty(await _database.FieldTypes.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.Empty(await _database.ContentTypes.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.Empty(await _database.FieldDefinitions.AsNoTracking().Where(x => x.ContentTypeId == seed.ContentTypeId).ToArrayAsync());
    Assert.Empty(await _database.Contents.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.Empty(await _database.ContentLocales.AsNoTracking().Where(x => x.ContentId == seed.ContentId).ToArrayAsync());
    Assert.Empty(await _database.PublishedContents.AsNoTracking().Where(x => x.ContentId == seed.ContentId).ToArrayAsync());
    Assert.Empty(await _database.FieldIndex.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.Empty(await _database.UniqueIndex.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.Empty(await _database.Roles.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.Empty(await _database.Users.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.Empty(await _database.UserIdentifiers.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.Empty(await _database.UserRoles.AsNoTracking().Where(x => x.UserId == seed.UserId).ToArrayAsync());
    Assert.Empty(await _database.ApiKeys.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.Empty(await _database.ApiKeyRoles.AsNoTracking().Where(x => x.ApiKeyId == seed.ApiKeyId).ToArrayAsync());
    Assert.Empty(await _database.Sessions.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.Empty(await _database.OneTimePasswords.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.Empty(await _database.Senders.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.Empty(await _database.Templates.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.Empty(await _database.Messages.AsNoTracking().Where(x => x.RealmId == seed.RowId).ToArrayAsync());
    Assert.Empty(await _database.Recipients.AsNoTracking().Where(x => x.MessageId == seed.MessageId).ToArrayAsync());
  }

  private async Task AssertActorsSoftDeletedAsync(RealmSeed seed)
  {
    ActorEntity userActor = await _database.Actors.AsNoTracking().SingleAsync(x => x.Key == seed.UserActorKey);
    Assert.True(userActor.IsDeleted);
    Assert.Null(userActor.RealmId);
    Assert.Equal(ActorType.User, userActor.Type);

    ActorEntity apiKeyActor = await _database.Actors.AsNoTracking().SingleAsync(x => x.Key == seed.ApiKeyActorKey);
    Assert.True(apiKeyActor.IsDeleted);
    Assert.Null(apiKeyActor.RealmId);
    Assert.Equal(ActorType.ApiKey, apiKeyActor.Type);
  }

  private async Task AssertPlatformIntactAsync()
  {
    UserEntity admin = await _database.Users.AsNoTracking().SingleAsync(x => x.RealmId == null && x.UniqueName == "admin");
    Assert.False(string.IsNullOrWhiteSpace(admin.PasswordHash));

    LanguageEntity platformLanguage = await _database.Languages.AsNoTracking().SingleAsync(x => x.RealmId == null && x.IsDefault);
    Assert.Equal("en", platformLanguage.Code);

    ActorEntity adminActor = await _database.Actors.AsNoTracking().SingleAsync(x => x.Id == admin.Id && x.Type == ActorType.User);
    Assert.False(adminActor.IsDeleted);
    Assert.Null(adminActor.RealmId);
    Assert.Equal("admin", adminActor.DisplayName);
  }

  private static FieldDefinition CreateField(
    FieldTypeId fieldTypeId,
    string uniqueName,
    bool isInvariant,
    bool isRequired = false,
    bool isIndexed = false,
    bool isUnique = false)
  {
    return new FieldDefinitionBuilder()
      .WithFieldTypeId(fieldTypeId)
      .WithUniqueName(uniqueName)
      .WithDisplayName(uniqueName)
      .WithIsInvariant(isInvariant)
      .WithIsRequired(isRequired)
      .WithIsIndexed(isIndexed)
      .WithIsUnique(isUnique)
      .Build();
  }

  private static void AssertActor(ActorDto actor)
  {
    Assert.Equal(ActorType.User, actor.Type);
    Assert.Equal("admin", actor.DisplayName);
    Assert.Null(actor.RealmId);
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

  private async Task UseRealmAsync(Realm realm)
  {
    Context.Realm = realm;
    ResolvedRealm? resolved = await _realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
  }

  private Task UsePlatformAsync()
  {
    Context.Realm = null;
    Context.RealmRowId = null;
    return Task.CompletedTask;
  }

  private sealed record RealmSeed(
    Realm Realm,
    int RowId,
    int ContentId,
    int ContentTypeId,
    int UserId,
    int ApiKeyId,
    int MessageId,
    string UserActorKey,
    string ApiKeyActorKey);
}
