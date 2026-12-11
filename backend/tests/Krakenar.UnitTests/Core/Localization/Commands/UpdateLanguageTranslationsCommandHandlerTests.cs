using FluentValidation;
using Krakenar.Contracts.Localization;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Moq;

namespace Krakenar.Core.Localization.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateLanguageTranslationsCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly DateTime _now = new(2026, 12, 10, 22, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<ILanguageQuerier> _languageQuerier = new();
  private readonly Mock<ILanguageRepository> _languageRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly UpdateLanguageTranslationsCommandHandler _handler;

  public UpdateLanguageTranslationsCommandHandlerTests()
  {
    _handler = new UpdateLanguageTranslationsCommandHandler(
      _applicationContext.Object,
      _languageQuerier.Object,
      _languageRepository.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, It.IsAny<Language>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should update translations, save the language, and return the DTO.")]
  public async Task Given_ValidPayload_When_HandleAsync_Then_Updated()
  {
    Guid id = Guid.NewGuid();
    LanguageId languageId = new(realmId: null, id);
    Language language = new(languageId, new Locale("fr"));
    language.UpdateTranslations(new Dictionary<Identifier, TranslationValue?>
    {
      [new Identifier("ToRemove")] = new("Old")
    });
    language.ClearChanges();

    UpdateLanguageTranslationsPayload payload = new()
    {
      Translations =
      [
        new TranslationUpdate("Greeting", "  Bonjour  "),
        new TranslationUpdate("ToRemove", "   ")
      ]
    };
    LanguageDto expected = new() { Id = id };

    _languageRepository.Setup(x => x.LoadAsync(languageId, _cancellationToken)).ReturnsAsync(language);
    _languageQuerier.Setup(x => x.ReadAsync(language, _cancellationToken)).ReturnsAsync(expected);

    LanguageDto result = await _handler.HandleAsync(new UpdateLanguageTranslationsCommand(id, payload), _cancellationToken);

    Assert.Same(expected, result);
    Assert.Equal(new TranslationValue("Bonjour"), language.Translations[new Identifier("Greeting")]);
    Assert.False(language.Translations.ContainsKey(new Identifier("ToRemove")));
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, language, _cancellationToken), Times.Once);
    _languageRepository.Verify(x => x.SaveAsync(language, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    UpdateLanguageTranslationsPayload payload = new()
    {
      Translations =
      [
        new TranslationUpdate("Dup", "1"),
        new TranslationUpdate("Dup", "2")
      ]
    };

    await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new UpdateLanguageTranslationsCommand(Guid.NewGuid(), payload), _cancellationToken));

    _languageRepository.Verify(x => x.LoadAsync(It.IsAny<LanguageId>(), It.IsAny<CancellationToken>()), Times.Never);
    _languageRepository.Verify(x => x.SaveAsync(It.IsAny<Language>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when the language is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    Guid id = Guid.NewGuid();
    _languageRepository.Setup(x => x.LoadAsync(It.IsAny<LanguageId>(), _cancellationToken)).ReturnsAsync((Language?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new UpdateLanguageTranslationsCommand(id, new UpdateLanguageTranslationsPayload()), _cancellationToken));

    _languageRepository.Verify(x => x.SaveAsync(It.IsAny<Language>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw PermissionDeniedException when permission is denied.")]
  public async Task Given_PermissionDenied_When_HandleAsync_Then_PermissionDeniedException()
  {
    Guid id = Guid.NewGuid();
    LanguageId languageId = new(realmId: null, id);
    Language language = new(languageId, new Locale("fr"));

    _languageRepository.Setup(x => x.LoadAsync(languageId, _cancellationToken)).ReturnsAsync(language);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, language, _cancellationToken))
      .ThrowsAsync(new PermissionDeniedException(_party, Actions.Update, language.GetEntityKey(), realmId: null));

    await Assert.ThrowsAsync<PermissionDeniedException>(
      () => _handler.HandleAsync(new UpdateLanguageTranslationsCommand(id, new UpdateLanguageTranslationsPayload()), _cancellationToken));

    _languageRepository.Verify(x => x.SaveAsync(It.IsAny<Language>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
