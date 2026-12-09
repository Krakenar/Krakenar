using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Moq;

namespace Krakenar.Core.Realms.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateRealmCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IRealmManager> _realmManager = new();
  private readonly Mock<IRealmQuerier> _realmQuerier = new();
  private readonly Mock<IRealmRepository> _realmRepository = new();

  private readonly UpdateRealmCommandHandler _handler;
  private readonly ActingParty _party;

  public UpdateRealmCommandHandlerTests()
  {
    _handler = new UpdateRealmCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _realmManager.Object,
      _realmQuerier.Object,
      _realmRepository.Object);

    _party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.Setup(x => x.SaveChangesAsync(_cancellationToken)).ReturnsAsync(1);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _realmManager.Setup(x => x.EnsureUniqueAsync(It.IsAny<Realm>(), _cancellationToken)).Returns(Task.CompletedTask);
    _realmRepository.Setup(x => x.LoadAsync(It.IsAny<Guid>(), _cancellationToken)).ReturnsAsync((Realm?)null);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the realm was not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = _faker.Random.Guid();

    var exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new UpdateRealmCommand(id, new UpdateRealmPayload()), _cancellationToken));

    Assert.Equal(Realm.EntityType, exception.Data["EntityType"]);
    Assert.Equal(id.ToString(), exception.Data["AttemptedValue"]);
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()), Times.Never);
    _realmRepository.Verify(x => x.Update(It.IsAny<Realm>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should update the realm.")]
  public async Task Given_Realm_When_HandleAsync_Then_Updated()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("old-slug").Build();
    _realmRepository.Setup(x => x.LoadAsync(realm.Id, _cancellationToken)).ReturnsAsync(realm);

    string displayName = _faker.Company.CompanyName().Trim();
    string description = _faker.Lorem.Sentence().Trim();
    string key = Key();
    string value = _faker.Commerce.Product();
    UpdateRealmPayload payload = new()
    {
      UniqueSlug = "new-slug",
      DisplayName = new Optional<string>($"  {displayName}  "),
      Description = new Optional<string>($"  {description}  "),
      Url = new Optional<string>("https://example.com/realm"),
      UniqueNameSettings = new UniqueNameSettingsDto("abc"),
      PasswordSettings = new PasswordSettingsDto(10, 4, false, true, true, true, "PBKDF2"),
      RequireUniqueEmail = false,
      RequireConfirmedAccount = false,
      CustomAttributes = [new CustomAttributeDto(key, value)]
    };
    RealmDto dto = new()
    {
      Id = realm.Id,
      UniqueSlug = "new-slug"
    };
    _realmQuerier.Setup(x => x.ReadAsync(realm, _cancellationToken)).ReturnsAsync(dto);

    RealmDto? result = await _handler.HandleAsync(new UpdateRealmCommand(realm.Id, payload), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal("new-slug", realm.UniqueSlug);
    Assert.Equal(displayName, realm.DisplayName);
    Assert.Equal(description, realm.Description);
    Assert.Equal("https://example.com/realm", realm.Url);
    Assert.Equal("abc", realm.AllowedUniqueNameCharacters);
    Assert.Equal(10, realm.RequiredPasswordLength);
    Assert.Equal(4, realm.RequiredPasswordUniqueChars);
    Assert.False(realm.PasswordsRequireNonAlphanumeric);
    Assert.False(realm.RequireUniqueEmail);
    Assert.False(realm.RequireConfirmedAccount);
    IReadOnlyDictionary<string, string> customAttributes = CustomAttributesHelper.Decode(realm.CustomAttributes);
    Assert.Equal(value, Assert.Single(customAttributes).Value);
    Assert.Equal(key, Assert.Single(customAttributes).Key);

    _permissionService.Verify(x => x.CheckAsync(Actions.Update, realm, _cancellationToken), Times.Once);
    _realmManager.Verify(x => x.EnsureUniqueAsync(realm, _cancellationToken), Times.Once);
    _realmRepository.Verify(x => x.Update(realm), Times.Once);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should keep the realm unchanged when the payload does not request a change.")]
  public async Task Given_BlankChanges_When_HandleAsync_Then_RealmUnchanged()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("acme").Build();
    realm.Update(
      new Optional<DisplayName>(new DisplayName("Acme")),
      new Optional<Description>(new Description("The Acme realm.")),
      url: null,
      updatedOn: null,
      party: _party);
    string? allowedCharacters = realm.AllowedUniqueNameCharacters;
    int requiredLength = realm.RequiredPasswordLength;
    bool requireUniqueEmail = realm.RequireUniqueEmail;
    bool requireConfirmedAccount = realm.RequireConfirmedAccount;
    _realmRepository.Setup(x => x.LoadAsync(realm.Id, _cancellationToken)).ReturnsAsync(realm);
    _realmQuerier.Setup(x => x.ReadAsync(realm, _cancellationToken)).ReturnsAsync(new RealmDto { Id = realm.Id });

    UpdateRealmPayload payload = new()
    {
      UniqueSlug = "   ",
      DisplayName = null,
      Description = null,
      Url = null,
      UniqueNameSettings = null,
      PasswordSettings = null,
      RequireUniqueEmail = null,
      RequireConfirmedAccount = null,
      CustomAttributes = null
    };
    Assert.NotNull(await _handler.HandleAsync(new UpdateRealmCommand(realm.Id, payload), _cancellationToken));

    Assert.Equal("acme", realm.UniqueSlug);
    Assert.Equal("Acme", realm.DisplayName);
    Assert.Equal("The Acme realm.", realm.Description);
    Assert.Equal(allowedCharacters, realm.AllowedUniqueNameCharacters);
    Assert.Equal(requiredLength, realm.RequiredPasswordLength);
    Assert.Equal(requireUniqueEmail, realm.RequireUniqueEmail);
    Assert.Equal(requireConfirmedAccount, realm.RequireConfirmedAccount);
    Assert.Null(realm.CustomAttributes);
    _realmRepository.Verify(x => x.Update(realm), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is not valid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    UpdateRealmPayload payload = new()
    {
      UniqueSlug = "Bad Slug!",
      DisplayName = new Optional<string>(_faker.Random.String2(999)),
      PasswordSettings = new PasswordSettingsDto(1, 8, true, true, true, true, string.Empty),
      CustomAttributes = [new CustomAttributeDto("123_invalid", string.Empty)]
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new UpdateRealmCommand(_faker.Random.Guid(), payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == "UniqueSlug");
    Assert.Contains(exception.Errors, e => e.ErrorCode == "MaximumLengthValidator" && e.PropertyName == "DisplayName.Value");
    Assert.Contains(exception.Errors, e => e.PropertyName.Contains("PasswordSettings"));
    Assert.Contains(exception.Errors, e => e.ErrorCode == "IdentifierValidator" && e.PropertyName == "CustomAttributes[0].Key");
    _realmRepository.Verify(x => x.LoadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not update the realm when the permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotUpdated()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("acme").Build();
    _realmRepository.Setup(x => x.LoadAsync(realm.Id, _cancellationToken)).ReturnsAsync(realm);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, realm, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.Update, realm.GetEntityId(), realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new UpdateRealmCommand(realm.Id, new UpdateRealmPayload { UniqueSlug = "other" }), _cancellationToken));

    Assert.Equal("acme", realm.UniqueSlug);
    _realmManager.Verify(x => x.EnsureUniqueAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
    _realmRepository.Verify(x => x.Update(It.IsAny<Realm>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not update the realm when the unique slug is already used.")]
  public async Task Given_Conflict_When_HandleAsync_Then_NotUpdated()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("acme").Build();
    _realmRepository.Setup(x => x.LoadAsync(realm.Id, _cancellationToken)).ReturnsAsync(realm);
    _realmManager.Setup(x => x.EnsureUniqueAsync(realm, _cancellationToken))
      .ThrowsAsync(new UniqueSlugAlreadyUsedException(realm.Id, _faker.Random.Guid(), "other", nameof(Realm.UniqueSlug)));

    await Assert.ThrowsAsync<UniqueSlugAlreadyUsedException>(
      () => _handler.HandleAsync(new UpdateRealmCommand(realm.Id, new UpdateRealmPayload { UniqueSlug = "other" }), _cancellationToken));

    _realmRepository.Verify(x => x.Update(It.IsAny<Realm>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should reject a null payload.")]
  public async Task Given_NullPayload_When_HandleAsync_Then_InvalidOperationException()
  {
    var exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new UpdateRealmCommand(_faker.Random.Guid(), null!), _cancellationToken));

    Assert.Equal("Cannot pass a null model to Validate/ValidateAsync. The root model must be non-null.", exception.Message);
  }

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
}
