using Bogus;
using Moq;

namespace Krakenar.Core.Localization;

[Trait(Traits.Category, Categories.Unit)]
public class LanguageManagerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<ILanguageQuerier> _languageQuerier = new();
  private readonly Mock<ILanguageRepository> _languageRepository = new();
  private readonly LanguageManager _manager;

  public LanguageManagerTests()
  {
    _cancellationToken = default;
    _manager = new LanguageManager(_applicationContext.Object, _languageQuerier.Object, _languageRepository.Object);
  }

  [Fact(DisplayName = "FindAsync: it should load the language by LanguageId when the input is a Guid.")]
  public async Task Given_GuidFound_When_FindAsync_Then_Returned()
  {
    Guid id = _faker.Random.Guid();
    LanguageId languageId = new(realmId: null, id);
    Language language = new(languageId, new Locale("en"));
    _languageRepository.Setup(x => x.LoadAsync(languageId, _cancellationToken)).ReturnsAsync(language);

    Language result = await _manager.FindAsync(id.ToString(), "Language", _cancellationToken);

    Assert.Same(language, result);
    _languageRepository.Verify(x => x.LoadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "FindAsync: it should fall back to locale when not found by Guid.")]
  public async Task Given_GuidNotFound_When_FindAsync_Then_FallbackToLocale()
  {
    string value = _faker.Random.Guid().ToString();
    Language language = new(LanguageId.NewId(null), new Locale("fr"));
    _languageRepository.Setup(x => x.LoadAsync(It.IsAny<LanguageId>(), _cancellationToken)).ReturnsAsync((Language?)null);
    _languageRepository.Setup(x => x.LoadAsync(value, _cancellationToken)).ReturnsAsync(language);

    Language result = await _manager.FindAsync(value, "Language", _cancellationToken);

    Assert.Same(language, result);
  }

  [Fact(DisplayName = "FindAsync: it should load by locale.")]
  public async Task Given_Locale_When_FindAsync_Then_Returned()
  {
    Language language = new(LanguageId.NewId(null), new Locale("en-US"));
    _languageRepository.Setup(x => x.LoadAsync("en-US", _cancellationToken)).ReturnsAsync(language);

    Language result = await _manager.FindAsync("en-US", "Language", _cancellationToken);

    Assert.Same(language, result);
  }

  [Fact(DisplayName = "FindAsync: it should throw EntityNotFoundException when the language is not found.")]
  public async Task Given_NotFound_When_FindAsync_Then_EntityNotFoundException()
  {
    _languageRepository.Setup(x => x.LoadAsync("missing", _cancellationToken)).ReturnsAsync((Language?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _manager.FindAsync("missing", "Language", _cancellationToken));
  }

  [Fact(DisplayName = "SaveAsync: it should not query when the locale has not changed.")]
  public async Task Given_LocaleNotChanged_When_SaveAsync_Then_NotQueried()
  {
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    language.ClearChanges();
    language.SetDefault(true);

    await _manager.SaveAsync(language, _cancellationToken);

    _languageQuerier.Verify(x => x.FindIdAsync(It.IsAny<Locale>(), It.IsAny<CancellationToken>()), Times.Never);
    _languageRepository.Verify(x => x.SaveAsync(language, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should accept a locale that is not used.")]
  public async Task Given_UnusedLocale_When_SaveAsync_Then_Saved()
  {
    Language language = new(LanguageId.NewId(null), new Locale("fr-CA"));
    _languageQuerier.Setup(x => x.FindIdAsync(language.Locale, _cancellationToken)).ReturnsAsync((LanguageId?)null);

    await _manager.SaveAsync(language, _cancellationToken);

    _languageQuerier.Verify(x => x.FindIdAsync(language.Locale, _cancellationToken), Times.Once);
    _languageRepository.Verify(x => x.SaveAsync(language, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should accept a locale that already belongs to the language.")]
  public async Task Given_SameId_When_SaveAsync_Then_Saved()
  {
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    _languageQuerier.Setup(x => x.FindIdAsync(language.Locale, _cancellationToken)).ReturnsAsync(language.Id);

    await _manager.SaveAsync(language, _cancellationToken);

    _languageRepository.Verify(x => x.SaveAsync(language, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should throw LocaleAlreadyUsedException when another language uses the locale.")]
  public async Task Given_Conflict_When_SaveAsync_Then_LocaleAlreadyUsedException()
  {
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    LanguageId conflictId = LanguageId.NewId(null);
    _languageQuerier.Setup(x => x.FindIdAsync(language.Locale, _cancellationToken)).ReturnsAsync(conflictId);

    var exception = await Assert.ThrowsAsync<LocaleAlreadyUsedException>(
      () => _manager.SaveAsync(language, _cancellationToken));

    Assert.Equal(language.EntityId, exception.Data["LanguageId"]);
    Assert.Equal(conflictId.EntityId, exception.Data["ConflictId"]);
    Assert.Equal("en", exception.Data["AttemptedValue"]);
    _languageRepository.Verify(x => x.SaveAsync(It.IsAny<Language>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
