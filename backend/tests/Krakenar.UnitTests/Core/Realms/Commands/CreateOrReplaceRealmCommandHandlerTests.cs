using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Actors;
using Krakenar.Core.Encryption;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;
using Krakenar.Core.Tokens;
using Moq;

namespace Krakenar.Core.Realms.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceRealmCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IEncryptionManager> _encryptionManager = new();
  private readonly Mock<ILanguageQuerier> _languageQuerier = new();
  private readonly Mock<ILanguageRepository> _languageRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IRealmManager> _realmManager = new();
  private readonly Mock<IRealmQuerier> _realmQuerier = new();
  private readonly Mock<IRealmRepository> _realmRepository = new();
  private readonly Mock<ITokenManager> _tokenManager = new();

  private readonly CreateOrReplaceRealmCommandHandler _handler;
  private readonly ActingParty _party;
  private readonly string _secret = new('s', SigningKey.MinimumLength);
  private readonly SigningKey _signingKey = new(new string('e', SigningKey.MinimumLength));

  public CreateOrReplaceRealmCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new CreateOrReplaceRealmCommandHandler(
      _applicationContext.Object,
      _encryptionManager.Object,
      _languageQuerier.Object,
      _languageRepository.Object,
      _permissionService.Object,
      _realmManager.Object,
      _realmQuerier.Object,
      _realmRepository.Object,
      _tokenManager.Object);

    _party = new ActingPartyBuilder().Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.RealmId).Returns((RealmId?)null);
    _applicationContext.SetupGet(x => x.Timestamp).Returns(DateTime.UtcNow);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _realmManager.Setup(x => x.SaveAsync(It.IsAny<Realm>(), _cancellationToken)).Returns(Task.CompletedTask);
    _realmRepository.Setup(x => x.LoadAsync(It.IsAny<RealmId>(), _cancellationToken)).ReturnsAsync((Realm?)null);
    _tokenManager.Setup(x => x.GenerateSecret()).Returns(_secret);
    _encryptionManager.Setup(x => x.Encrypt(_secret)).Returns(_signingKey.Value);
    _languageQuerier.Setup(x => x.FindDefaultLocaleAsync(null, _cancellationToken)).ReturnsAsync(new Locale("en"));
    _languageRepository.Setup(x => x.SaveAsync(It.IsAny<Language>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is not valid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceRealmPayload payload = new("Bad Slug!")
    {
      DisplayName = _faker.Random.String2(999),
      CustomAttributes = { ["123_invalid"] = string.Empty }
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceRealmCommand(payload, Id: null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == "UniqueSlug");
    Assert.Contains(exception.Errors, e => e.ErrorCode == "MaximumLengthValidator" && e.PropertyName == "DisplayName");
    Assert.Contains(exception.Errors, e => e.ErrorCode == "IdentifierValidator" && e.PropertyName.Contains("Key"));
    Assert.Contains(exception.Errors, e => e.ErrorCode == "NotEmptyValidator" && e.PropertyName.Contains("Value"));
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _realmManager.Verify(x => x.SaveAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
    _languageRepository.Verify(x => x.SaveAsync(It.IsAny<Language>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not save the realm when the unique slug is already used.")]
  public async Task Given_UniqueSlugConflict_When_HandleAsync_Then_NotSaved()
  {
    _realmManager.Setup(x => x.SaveAsync(It.IsAny<Realm>(), _cancellationToken))
      .ThrowsAsync(new UniqueSlugAlreadyUsedException(new RealmBuilder().WithUniqueSlug("acme").Build(), RealmId.NewId()));

    await Assert.ThrowsAsync<UniqueSlugAlreadyUsedException>(
      () => _handler.HandleAsync(new CreateOrReplaceRealmCommand(Payload(), Id: null), _cancellationToken));

    _realmQuerier.Verify(x => x.ReadAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
    _languageRepository.Verify(x => x.SaveAsync(It.IsAny<Language>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not create a realm when the permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotCreated()
  {
    _permissionService.Setup(x => x.CheckAsync(Actions.CreateRealm, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.CreateRealm, entity: null, realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new CreateOrReplaceRealmCommand(Payload(), Id: null), _cancellationToken));

    _tokenManager.Verify(x => x.GenerateSecret(), Times.Never);
    _encryptionManager.Verify(x => x.Encrypt(It.IsAny<string>()), Times.Never);
    _realmManager.Verify(x => x.SaveAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
    _languageRepository.Verify(x => x.SaveAsync(It.IsAny<Language>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Theory(DisplayName = "It should reject an empty or white-space unique slug.")]
  [InlineData("")]
  [InlineData("   ")]
  public async Task Given_BlankUniqueSlug_When_HandleAsync_Then_ValidationException(string uniqueSlug)
  {
    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceRealmCommand(new CreateOrReplaceRealmPayload(uniqueSlug), Id: null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "NotEmptyValidator" && e.PropertyName == "UniqueSlug");
    _realmManager.Verify(x => x.SaveAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
    _languageRepository.Verify(x => x.SaveAsync(It.IsAny<Language>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should accept a unique slug and a display name at the maximum length.")]
  public async Task Given_MaximumLength_When_HandleAsync_Then_Created()
  {
    string uniqueSlug = _faker.Random.String2(byte.MaxValue, "abcdefghijklmnopqrstuvwxyz");
    string displayName = _faker.Random.String2(byte.MaxValue, "abcdefghijklmnopqrstuvwxyz");
    CreateOrReplaceRealmPayload payload = new(uniqueSlug)
    {
      DisplayName = displayName
    };
    _realmQuerier.Setup(x => x.ReadAsync(It.IsAny<Realm>(), _cancellationToken)).ReturnsAsync(Dto());
    Realm? created = null;
    _realmManager.Setup(x => x.SaveAsync(It.IsAny<Realm>(), _cancellationToken)).Callback<Realm, CancellationToken>((realm, _) => created = realm).Returns(Task.CompletedTask);

    CreateOrReplaceRealmResult result = await _handler.HandleAsync(new CreateOrReplaceRealmCommand(payload, Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.NotNull(created);
    Assert.Equal(uniqueSlug, created.UniqueSlug.Value);
    Assert.Equal(displayName, created.DisplayName?.Value);
    Assert.Equal(_signingKey, created.SigningKey);
    _languageRepository.Verify(x => x.SaveAsync(It.Is<Language>(language => language.IsDefault && language.Locale.Code == "en" && Equals(language.RealmId, created.Id)), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should reject a unique slug that is one character over the maximum length.")]
  public async Task Given_UniqueSlugTooLong_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceRealmPayload payload = new(_faker.Random.String2(byte.MaxValue + 1, "abcdefghijklmnopqrstuvwxyz"));

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceRealmCommand(payload, Id: null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "MaximumLengthValidator" && e.PropertyName == "UniqueSlug");
    _realmManager.Verify(x => x.SaveAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
    _languageRepository.Verify(x => x.SaveAsync(It.IsAny<Language>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should clear a white-space display name and description.")]
  public async Task Given_WhiteSpaceText_When_HandleAsync_Then_Cleared()
  {
    CreateOrReplaceRealmPayload payload = new("acme")
    {
      DisplayName = "   ",
      Description = "\t"
    };
    _realmQuerier.Setup(x => x.ReadAsync(It.IsAny<Realm>(), _cancellationToken)).ReturnsAsync(Dto());
    Realm? created = null;
    _realmManager.Setup(x => x.SaveAsync(It.IsAny<Realm>(), _cancellationToken)).Callback<Realm, CancellationToken>((realm, _) => created = realm).Returns(Task.CompletedTask);

    await _handler.HandleAsync(new CreateOrReplaceRealmCommand(payload, Id: null), _cancellationToken);

    Assert.NotNull(created);
    Assert.Null(created.DisplayName);
    Assert.Null(created.Description);
    _languageRepository.Verify(x => x.SaveAsync(It.Is<Language>(language => language.IsDefault && language.Locale.Code == "en" && Equals(language.RealmId, created.Id)), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should replace a realm without changing an identical unique slug.")]
  public async Task Given_SameUniqueSlug_When_HandleAsync_Then_Replaced()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("acme").Build();
    realm.Update(
      new Optional<DisplayName>(new DisplayName("Old")),
      description: null,
      url: null,
      uniqueNameSettings: null,
      passwordSettings: null,
      requireUniqueEmail: null,
      requireConfirmedAccount: null,
      customAttributes: null);
    _realmRepository.Setup(x => x.LoadAsync(realm.Id, _cancellationToken)).ReturnsAsync(realm);
    _realmQuerier.Setup(x => x.ReadAsync(realm, _cancellationToken)).ReturnsAsync(Dto());
    CreateOrReplaceRealmPayload payload = new("acme")
    {
      DisplayName = " Acme "
    };

    CreateOrReplaceRealmResult result = await _handler.HandleAsync(new CreateOrReplaceRealmCommand(payload, realm.Id.ToGuid()), _cancellationToken);

    Assert.False(result.Created);
    Assert.Equal("acme", realm.UniqueSlug.Value);
    Assert.Equal("Acme", realm.DisplayName?.Value);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, realm, _cancellationToken), Times.Once);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateRealm, It.IsAny<CancellationToken>()), Times.Never);
    _realmManager.Verify(x => x.SaveAsync(realm, _cancellationToken), Times.Once);
    _languageQuerier.Verify(x => x.FindDefaultLocaleAsync(It.IsAny<RealmId?>(), It.IsAny<CancellationToken>()), Times.Never);
    _languageRepository.Verify(x => x.SaveAsync(It.IsAny<Language>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not change the loaded realm when replacing it is denied.")]
  public async Task Given_ReplacePermissionDenied_When_HandleAsync_Then_RealmUnchanged()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("acme").Build();
    realm.Update(
      new Optional<DisplayName>(new DisplayName("Acme")),
      description: null,
      url: null,
      uniqueNameSettings: null,
      passwordSettings: null,
      requireUniqueEmail: null,
      requireConfirmedAccount: null,
      customAttributes: null);
    _realmRepository.Setup(x => x.LoadAsync(realm.Id, _cancellationToken)).ReturnsAsync(realm);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, realm, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.Update, realm.GetEntityKey(), realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new CreateOrReplaceRealmCommand(new CreateOrReplaceRealmPayload("other"), realm.Id.ToGuid()), _cancellationToken));

    Assert.Equal("acme", realm.UniqueSlug.Value);
    Assert.Equal("Acme", realm.DisplayName?.Value);
    _realmManager.Verify(x => x.SaveAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
    _languageRepository.Verify(x => x.SaveAsync(It.IsAny<Language>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should create a default language from the platform locale when a realm is created.")]
  public async Task Given_PlatformDefaultLocale_When_HandleAsync_Then_DefaultLanguageCreated()
  {
    _languageQuerier.Setup(x => x.FindDefaultLocaleAsync(null, _cancellationToken)).ReturnsAsync(new Locale("fr-CA"));
    _realmQuerier.Setup(x => x.ReadAsync(It.IsAny<Realm>(), _cancellationToken)).ReturnsAsync(Dto());
    Realm? created = null;
    Language? language = null;
    _realmManager.Setup(x => x.SaveAsync(It.IsAny<Realm>(), _cancellationToken)).Callback<Realm, CancellationToken>((realm, _) => created = realm).Returns(Task.CompletedTask);
    _languageRepository.Setup(x => x.SaveAsync(It.IsAny<Language>(), _cancellationToken)).Callback<Language, CancellationToken>((saved, _) => language = saved).Returns(Task.CompletedTask);

    CreateOrReplaceRealmResult result = await _handler.HandleAsync(new CreateOrReplaceRealmCommand(Payload(), Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.NotNull(created);
    Assert.NotNull(language);
    Assert.True(language.IsDefault);
    Assert.Equal("fr-CA", language.Locale.Code);
    Assert.Equal(created.Id, language.RealmId);
    Assert.Equal(_applicationContext.Object.Timestamp, language.CreatedOn);
    Assert.Equal(_party.Principal, language.CreatedBy);
    _languageQuerier.Verify(x => x.FindDefaultLocaleAsync(null, _cancellationToken), Times.Once);
    _realmManager.Verify(x => x.SaveAsync(created, _cancellationToken), Times.Once);
    _languageRepository.Verify(x => x.SaveAsync(language, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should not save the realm when the platform default language is missing.")]
  public async Task Given_MissingPlatformDefaultLanguage_When_HandleAsync_Then_NotSaved()
  {
    _languageQuerier.Setup(x => x.FindDefaultLocaleAsync(null, _cancellationToken))
      .ThrowsAsync(new InvalidOperationException("The default language entity for realm 'Id=<null>' was not found."));

    await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new CreateOrReplaceRealmCommand(Payload(), Id: null), _cancellationToken));

    _realmManager.Verify(x => x.SaveAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
    _languageRepository.Verify(x => x.SaveAsync(It.IsAny<Language>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should reject a null payload.")]
  public async Task Given_NullPayload_When_HandleAsync_Then_InvalidOperationException()
  {
    var exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new CreateOrReplaceRealmCommand(null!, Id: null), _cancellationToken));

    Assert.Equal("Cannot pass a null model to Validate/ValidateAsync. The root model must be non-null.", exception.Message);
  }

  private CreateOrReplaceRealmPayload Payload() => new("acme-corp")
  {
    DisplayName = $"  {_faker.Company.CompanyName()}  ",
    Description = $"  {_faker.Lorem.Sentence()}  ",
    Url = "https://example.com/realm",
    UniqueNameSettings = new UniqueNameSettingsDto("abcXYZ"),
    PasswordSettings = new PasswordSettingsDto(10, 4, false, true, true, true, "PBKDF2"),
    RequireUniqueEmail = false,
    RequireConfirmedAccount = true,
    CustomAttributes = { [Key()] = $"  {_faker.Commerce.Product()}  " }
  };

  private RealmDto Dto() => new()
  {
    Id = _faker.Random.Guid(),
    UniqueSlug = "acme-corp"
  };

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
}
