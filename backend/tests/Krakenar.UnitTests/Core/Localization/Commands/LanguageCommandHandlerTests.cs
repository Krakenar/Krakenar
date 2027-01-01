using Krakenar.Builders;
using Krakenar.Contracts.Localization;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Moq;

namespace Krakenar.Core.Localization.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class LanguageCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<ILanguageManager> _languageManager = new();
  private readonly Mock<ILanguageQuerier> _languageQuerier = new();
  private readonly Mock<ILanguageRepository> _languageRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly CreateOrReplaceLanguageCommandHandler _createOrReplaceHandler;
  private readonly DeleteLanguageCommandHandler _deleteHandler;
  private readonly SetDefaultLanguageCommandHandler _setDefaultHandler;
  private readonly ActingParty _party;

  public LanguageCommandHandlerTests()
  {
    _cancellationToken = default;
    _createOrReplaceHandler = new CreateOrReplaceLanguageCommandHandler(
      _applicationContext.Object,
      _languageManager.Object,
      _languageQuerier.Object,
      _languageRepository.Object,
      _permissionService.Object);

    _deleteHandler = new DeleteLanguageCommandHandler(
      _applicationContext.Object,
      _languageQuerier.Object,
      _languageRepository.Object,
      _permissionService.Object);

    _setDefaultHandler = new SetDefaultLanguageCommandHandler(
      _applicationContext.Object,
      _languageQuerier.Object,
      _languageRepository.Object,
      _permissionService.Object);

    _party = new ActingPartyBuilder().WithPrincipal(ActorId.System).Build();
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.RealmId).Returns((RealmId?)null);
    _applicationContext.SetupGet(x => x.Timestamp).Returns(DateTime.UtcNow);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _languageManager.Setup(x => x.SaveAsync(It.IsAny<Language>(), _cancellationToken)).Returns(Task.CompletedTask);
    _languageRepository.Setup(x => x.LoadAsync(It.IsAny<LanguageId>(), _cancellationToken)).ReturnsAsync((Language?)null);
  }

  [Fact(DisplayName = "CreateOrReplace: it should create a new language.")]
  public async Task Given_NewLanguage_When_CreateOrReplace_Then_Created()
  {
    Language? saved = null;
    _languageManager.Setup(x => x.SaveAsync(It.IsAny<Language>(), _cancellationToken))
      .Callback<Language, CancellationToken>((language, _) => saved = language)
      .Returns(Task.CompletedTask);
    _languageQuerier.Setup(x => x.ReadAsync(It.IsAny<Language>(), _cancellationToken))
      .ReturnsAsync((Language language, CancellationToken _) => new LanguageDto { Id = language.EntityId });

    CreateOrReplaceLanguageResult result = await _createOrReplaceHandler.HandleAsync(
      new CreateOrReplaceLanguageCommand(new CreateOrReplaceLanguagePayload("fr-CA"), Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.NotNull(saved);
    Assert.Equal("fr-CA", saved.Locale.Code);
    Assert.False(saved.IsDefault);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateLanguage, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "CreateOrReplace: it should replace an existing language.")]
  public async Task Given_ExistingLanguage_When_CreateOrReplace_Then_Replaced()
  {
    Language existing = new(LanguageId.NewId(null), new Locale("en"));
    _languageRepository.Setup(x => x.LoadAsync(existing.Id, _cancellationToken)).ReturnsAsync(existing);
    _languageQuerier.Setup(x => x.ReadAsync(existing, _cancellationToken)).ReturnsAsync(new LanguageDto { Id = existing.EntityId });

    CreateOrReplaceLanguageResult result = await _createOrReplaceHandler.HandleAsync(
      new CreateOrReplaceLanguageCommand(new CreateOrReplaceLanguagePayload("fr"), existing.EntityId), _cancellationToken);

    Assert.False(result.Created);
    Assert.Equal("fr", existing.Locale.Code);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, existing, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "CreateOrReplace: it should throw ValidationException for an invalid locale.")]
  public async Task Given_InvalidLocale_When_CreateOrReplace_Then_ValidationException()
  {
    await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _createOrReplaceHandler.HandleAsync(new CreateOrReplaceLanguageCommand(new CreateOrReplaceLanguagePayload("   "), Id: null), _cancellationToken));

    _languageManager.Verify(x => x.SaveAsync(It.IsAny<Language>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "Delete: it should delete a non-default language.")]
  public async Task Given_NonDefaultLanguage_When_Delete_Then_Deleted()
  {
    Language language = new(LanguageId.NewId(null), new Locale("fr"), isDefault: false);
    LanguageDto dto = new() { Id = language.EntityId };
    _languageRepository.Setup(x => x.LoadAsync(language.Id, _cancellationToken)).ReturnsAsync(language);
    _languageQuerier.Setup(x => x.ReadAsync(language, _cancellationToken)).ReturnsAsync(dto);

    LanguageDto result = await _deleteHandler.HandleAsync(new DeleteLanguageCommand(language.EntityId), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(language.IsDeleted);
    _languageRepository.Verify(x => x.SaveAsync(language, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "Delete: it should throw CannotDeleteDefaultLanguageException for the default language.")]
  public async Task Given_DefaultLanguage_When_Delete_Then_CannotDeleteDefaultLanguageException()
  {
    Language language = new(LanguageId.NewId(null), new Locale("en"), isDefault: true);
    _languageRepository.Setup(x => x.LoadAsync(language.Id, _cancellationToken)).ReturnsAsync(language);

    await Assert.ThrowsAsync<CannotDeleteDefaultLanguageException>(
      () => _deleteHandler.HandleAsync(new DeleteLanguageCommand(language.EntityId), _cancellationToken));

    Assert.False(language.IsDeleted);
    _languageRepository.Verify(x => x.SaveAsync(It.IsAny<Language>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "Delete: it should throw EntityNotFoundException when the language is not found.")]
  public async Task Given_MissingLanguage_When_Delete_Then_EntityNotFoundException()
  {
    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _deleteHandler.HandleAsync(new DeleteLanguageCommand(Guid.NewGuid()), _cancellationToken));
  }

  [Fact(DisplayName = "SetDefault: it should switch the default language and save both.")]
  public async Task Given_NonDefaultLanguage_When_SetDefault_Then_Switched()
  {
    Language currentDefault = new(LanguageId.NewId(null), new Locale("en"), isDefault: true);
    Language target = new(LanguageId.NewId(null), new Locale("fr"), isDefault: false);
    LanguageDto dto = new() { Id = target.EntityId, IsDefault = true };

    _languageRepository.Setup(x => x.LoadAsync(target.Id, _cancellationToken)).ReturnsAsync(target);
    _languageRepository.Setup(x => x.LoadDefaultAsync(_cancellationToken)).ReturnsAsync(currentDefault);
    _languageQuerier.Setup(x => x.ReadAsync(target, _cancellationToken)).ReturnsAsync(dto);

    LanguageDto result = await _setDefaultHandler.HandleAsync(new SetDefaultLanguageCommand(target.EntityId), _cancellationToken);

    Assert.Same(dto, result);
    Assert.False(currentDefault.IsDefault);
    Assert.True(target.IsDefault);
    _permissionService.Verify(x => x.CheckAsync(Actions.SetDefault, target, _cancellationToken), Times.Once);
    _languageRepository.Verify(
      x => x.SaveAsync(It.Is<IEnumerable<Language>>(languages => languages.SequenceEqual(new[] { currentDefault, target })), _cancellationToken),
      Times.Once);
  }

  [Fact(DisplayName = "SetDefault: it should be a no-op when the language is already default.")]
  public async Task Given_AlreadyDefaultLanguage_When_SetDefault_Then_NoSave()
  {
    Language target = new(LanguageId.NewId(null), new Locale("en"), isDefault: true);
    LanguageDto dto = new() { Id = target.EntityId, IsDefault = true };

    _languageRepository.Setup(x => x.LoadAsync(target.Id, _cancellationToken)).ReturnsAsync(target);
    _languageQuerier.Setup(x => x.ReadAsync(target, _cancellationToken)).ReturnsAsync(dto);

    LanguageDto result = await _setDefaultHandler.HandleAsync(new SetDefaultLanguageCommand(target.EntityId), _cancellationToken);

    Assert.Same(dto, result);
    _languageRepository.Verify(x => x.LoadDefaultAsync(It.IsAny<CancellationToken>()), Times.Never);
    _languageRepository.Verify(x => x.SaveAsync(It.IsAny<IEnumerable<Language>>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "SetDefault: it should throw EntityNotFoundException when the language is not found.")]
  public async Task Given_MissingLanguage_When_SetDefault_Then_EntityNotFoundException()
  {
    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _setDefaultHandler.HandleAsync(new SetDefaultLanguageCommand(Guid.NewGuid()), _cancellationToken));
  }
}
