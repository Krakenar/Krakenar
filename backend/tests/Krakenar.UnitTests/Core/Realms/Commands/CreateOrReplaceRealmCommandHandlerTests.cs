using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Actors;
using Krakenar.Core.Encryption;
using Krakenar.Core.Permissions;
using Krakenar.Core.Tokens;
using Moq;

namespace Krakenar.Core.Realms.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceRealmCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<IRealmManager> _realmManager = new();
  private readonly Mock<IRealmQuerier> _realmQuerier = new();
  private readonly Mock<IRealmRepository> _realmRepository = new();
  private readonly Mock<ISecretManager> _secretManager = new();

  private readonly CreateOrReplaceRealmCommandHandler _handler;
  private readonly ActingParty _party;
  private readonly EncryptedString _secret = new("generated-secret");

  public CreateOrReplaceRealmCommandHandlerTests()
  {
    _handler = new CreateOrReplaceRealmCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _realmManager.Object,
      _realmQuerier.Object,
      _realmRepository.Object,
      _secretManager.Object);

    _party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.Realm).Returns((Realm?)null);
    _applicationContext.Setup(x => x.SaveChangesAsync(_cancellationToken)).ReturnsAsync(1);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _realmManager.Setup(x => x.EnsureUniqueAsync(It.IsAny<Realm>(), _cancellationToken)).Returns(Task.CompletedTask);
    _realmRepository.Setup(x => x.LoadAsync(It.IsAny<Guid>(), _cancellationToken)).ReturnsAsync((Realm?)null);
    _secretManager.Setup(x => x.Generate()).Returns(_secret);
  }

  [Theory(DisplayName = "It should create a new realm.")]
  [InlineData(null)]
  [InlineData("73a33b25-91cf-4d70-9868-19a42473aecb")]
  public async Task Given_NotExists_When_HandleAsync_Then_Created(string? idValue)
  {
    Guid? id = idValue is null ? null : Guid.Parse(idValue);
    CreateOrReplaceRealmPayload payload = Payload();
    RealmDto dto = Dto();
    _realmQuerier.Setup(x => x.ReadAsync(It.IsAny<Realm>(), _cancellationToken)).ReturnsAsync(dto);

    Realm? created = null;
    _realmRepository.Setup(x => x.Add(It.IsAny<Realm>())).Callback<Realm>(realm => created = realm);

    CreateOrReplaceRealmResult result = await _handler.HandleAsync(new CreateOrReplaceRealmCommand(payload, id), _cancellationToken);

    Assert.True(result.Created);
    Assert.Same(dto, result.Realm);
    Assert.NotNull(created);
    Assert.Equal(payload.UniqueSlug, created.UniqueSlug);
    Assert.Equal(_secret.Value, created.EncryptedSecret);
    Assert.Equal(payload.DisplayName!.Trim(), created.DisplayName);
    Assert.Equal(payload.Description!.Trim(), created.Description);
    Assert.Equal(payload.Url, created.Url);
    Assert.Equal(payload.UniqueNameSettings.AllowedCharacters, created.AllowedUniqueNameCharacters);
    Assert.Equal(payload.PasswordSettings.RequiredLength, created.RequiredPasswordLength);
    Assert.Equal(payload.RequireUniqueEmail, created.RequireUniqueEmail);
    Assert.Equal(payload.RequireConfirmedAccount, created.RequireConfirmedAccount);
    Assert.Equal(payload.CustomAttributes[0].Value.Trim(), CustomAttributesHelper.Decode(created.CustomAttributes)[payload.CustomAttributes[0].Key]);
    Assert.Equal(_party.Principal.GetActorId(), created.CreatedBy);
    if (id.HasValue)
    {
      Assert.Equal(id.Value, created.Id);
      _realmRepository.Verify(x => x.LoadAsync(id.Value, _cancellationToken), Times.Once);
    }
    else
    {
      Assert.NotEqual(Guid.Empty, created.Id);
      _realmRepository.Verify(x => x.LoadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    _permissionService.Verify(x => x.CheckAsync(Actions.CreateRealm, _cancellationToken), Times.Once);
    _secretManager.Verify(x => x.Generate(), Times.Once);
    _realmManager.Verify(x => x.EnsureUniqueAsync(created, _cancellationToken), Times.Once);
    _realmRepository.Verify(x => x.Add(created), Times.Once);
    _realmRepository.Verify(x => x.Update(It.IsAny<Realm>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should replace an existing realm.")]
  public async Task Given_Found_When_HandleAsync_Then_Replaced()
  {
    Realm realm = new RealmBuilder()
      .WithUniqueSlug("old-slug")
      .WithParty(_party)
      .Build();
    realm.Update(new Optional<DisplayName>(new DisplayName("Old")), description: null, url: null, customAttributes: [new CustomAttribute(new Identifier("legacy"), bool.FalseString)]);
    _realmRepository.Setup(x => x.LoadAsync(realm.Id, _cancellationToken)).ReturnsAsync(realm);

    CreateOrReplaceRealmPayload payload = Payload();
    payload.UniqueSlug = "new-slug";
    RealmDto dto = Dto();
    _realmQuerier.Setup(x => x.ReadAsync(realm, _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceRealmResult result = await _handler.HandleAsync(new CreateOrReplaceRealmCommand(payload, realm.Id), _cancellationToken);

    Assert.False(result.Created);
    Assert.Same(dto, result.Realm);
    Assert.Equal("new-slug", realm.UniqueSlug);
    Assert.Equal(payload.DisplayName!.Trim(), realm.DisplayName);
    Assert.Equal(payload.Description!.Trim(), realm.Description);
    Assert.Equal(payload.Url, realm.Url);
    IReadOnlyDictionary<string, string> customAttributes = CustomAttributesHelper.Decode(realm.CustomAttributes);
    Assert.Equal(payload.CustomAttributes[0].Value.Trim(), customAttributes[payload.CustomAttributes[0].Key]);
    Assert.False(customAttributes.ContainsKey("legacy"));

    _permissionService.Verify(x => x.CheckAsync(Actions.Update, realm, _cancellationToken), Times.Once);
    _secretManager.Verify(x => x.Generate(), Times.Never);
    _realmManager.Verify(x => x.EnsureUniqueAsync(realm, _cancellationToken), Times.Once);
    _realmRepository.Verify(x => x.Update(realm), Times.Once);
    _realmRepository.Verify(x => x.Add(It.IsAny<Realm>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is not valid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceRealmPayload payload = new("Bad Slug!")
    {
      DisplayName = _faker.Random.String2(999),
      CustomAttributes = [new CustomAttributeDto("123_invalid", string.Empty)]
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceRealmCommand(payload, Id: null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == "UniqueSlug");
    Assert.Contains(exception.Errors, e => e.ErrorCode == "MaximumLengthValidator" && e.PropertyName == "DisplayName");
    Assert.Contains(exception.Errors, e => e.ErrorCode == "IdentifierValidator" && e.PropertyName == "CustomAttributes[0].Key");
    Assert.Contains(exception.Errors, e => e.ErrorCode == "NotEmptyValidator" && e.PropertyName == "CustomAttributes[0].Value");
    _permissionService.Verify(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _realmRepository.Verify(x => x.Add(It.IsAny<Realm>()), Times.Never);
  }

  [Fact(DisplayName = "It should not save the realm when the unique slug is already used.")]
  public async Task Given_UniqueSlugConflict_When_HandleAsync_Then_NotSaved()
  {
    _realmManager.Setup(x => x.EnsureUniqueAsync(It.IsAny<Realm>(), _cancellationToken))
      .ThrowsAsync(new UniqueSlugAlreadyUsedException(_faker.Random.Guid(), _faker.Random.Guid(), "acme", nameof(Realm.UniqueSlug)));

    await Assert.ThrowsAsync<UniqueSlugAlreadyUsedException>(
      () => _handler.HandleAsync(new CreateOrReplaceRealmCommand(Payload(), Id: null), _cancellationToken));

    _realmRepository.Verify(x => x.Add(It.IsAny<Realm>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should not create a realm when the permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_NotCreated()
  {
    _permissionService.Setup(x => x.CheckAsync(Actions.CreateRealm, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.CreateRealm, entity: null, realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new CreateOrReplaceRealmCommand(Payload(), Id: null), _cancellationToken));

    _secretManager.Verify(x => x.Generate(), Times.Never);
    _realmRepository.Verify(x => x.Add(It.IsAny<Realm>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Theory(DisplayName = "It should reject an empty or white-space unique slug.")]
  [InlineData("")]
  [InlineData("   ")]
  public async Task Given_BlankUniqueSlug_When_HandleAsync_Then_ValidationException(string uniqueSlug)
  {
    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceRealmCommand(new CreateOrReplaceRealmPayload(uniqueSlug), Id: null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "NotEmptyValidator" && e.PropertyName == "UniqueSlug");
    _realmRepository.Verify(x => x.Add(It.IsAny<Realm>()), Times.Never);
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
    _realmRepository.Setup(x => x.Add(It.IsAny<Realm>())).Callback<Realm>(realm => created = realm);

    CreateOrReplaceRealmResult result = await _handler.HandleAsync(new CreateOrReplaceRealmCommand(payload, Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.NotNull(created);
    Assert.Equal(uniqueSlug, created.UniqueSlug);
    Assert.Equal(displayName, created.DisplayName);
  }

  [Fact(DisplayName = "It should reject a unique slug that is one character over the maximum length.")]
  public async Task Given_UniqueSlugTooLong_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceRealmPayload payload = new(_faker.Random.String2(byte.MaxValue + 1, "abcdefghijklmnopqrstuvwxyz"));

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceRealmCommand(payload, Id: null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "MaximumLengthValidator" && e.PropertyName == "UniqueSlug");
  }

  [Fact(DisplayName = "It should reject duplicate custom attribute keys before creating the realm.")]
  public async Task Given_DuplicateCustomAttributes_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceRealmPayload payload = new("acme")
    {
      CustomAttributes = [new CustomAttributeDto("key", "one"), new CustomAttributeDto("key", "two")]
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceRealmCommand(payload, Id: null), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "CustomAttributesValidator" && e.PropertyName == "CustomAttributes");
    _realmRepository.Verify(x => x.LoadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    _realmRepository.Verify(x => x.Add(It.IsAny<Realm>()), Times.Never);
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
    _realmRepository.Setup(x => x.Add(It.IsAny<Realm>())).Callback<Realm>(realm => created = realm);

    await _handler.HandleAsync(new CreateOrReplaceRealmCommand(payload, Id: null), _cancellationToken);

    Assert.NotNull(created);
    Assert.Null(created.DisplayName);
    Assert.Null(created.Description);
  }

  [Fact(DisplayName = "It should replace a realm without changing an identical unique slug.")]
  public async Task Given_SameUniqueSlug_When_HandleAsync_Then_Replaced()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("acme").Build();
    realm.Update(new Optional<DisplayName>(new DisplayName("Old")), description: null, url: null);
    _realmRepository.Setup(x => x.LoadAsync(realm.Id, _cancellationToken)).ReturnsAsync(realm);
    _realmQuerier.Setup(x => x.ReadAsync(realm, _cancellationToken)).ReturnsAsync(Dto());
    CreateOrReplaceRealmPayload payload = new("acme")
    {
      DisplayName = " Acme "
    };

    CreateOrReplaceRealmResult result = await _handler.HandleAsync(new CreateOrReplaceRealmCommand(payload, realm.Id), _cancellationToken);

    Assert.False(result.Created);
    Assert.Equal("acme", realm.UniqueSlug);
    Assert.Equal("Acme", realm.DisplayName);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, realm, _cancellationToken), Times.Once);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateRealm, It.IsAny<CancellationToken>()), Times.Never);
    _realmRepository.Verify(x => x.Update(realm), Times.Once);
  }

  [Fact(DisplayName = "It should not change the loaded realm when replacing it is denied.")]
  public async Task Given_ReplacePermissionDenied_When_HandleAsync_Then_RealmUnchanged()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("acme").Build();
    realm.Update(new Optional<DisplayName>(new DisplayName("Acme")), description: null, url: null);
    _realmRepository.Setup(x => x.LoadAsync(realm.Id, _cancellationToken)).ReturnsAsync(realm);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, realm, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.Update, realm.GetEntityId(), realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new CreateOrReplaceRealmCommand(new CreateOrReplaceRealmPayload("other"), realm.Id), _cancellationToken));

    Assert.Equal("acme", realm.UniqueSlug);
    Assert.Equal("Acme", realm.DisplayName);
    _realmManager.Verify(x => x.EnsureUniqueAsync(It.IsAny<Realm>(), It.IsAny<CancellationToken>()), Times.Never);
    _realmRepository.Verify(x => x.Update(It.IsAny<Realm>()), Times.Never);
    _applicationContext.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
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
    CustomAttributes = [new CustomAttributeDto(Key(), $"  {_faker.Commerce.Product()}  ")]
  };

  private RealmDto Dto() => new()
  {
    Id = _faker.Random.Guid(),
    UniqueSlug = "acme-corp"
  };

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
}
