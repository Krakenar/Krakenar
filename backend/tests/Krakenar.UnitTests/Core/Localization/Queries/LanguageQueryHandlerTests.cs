using Krakenar.Contracts;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Search;
using Krakenar.Core.Realms;
using Moq;

namespace Krakenar.Core.Localization.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class LanguageQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<ILanguageQuerier> _languageQuerier = new();

  private readonly ReadLanguageQueryHandler _readHandler;
  private readonly SearchLanguagesQueryHandler _searchHandler;

  public LanguageQueryHandlerTests()
  {
    _cancellationToken = default;
    _readHandler = new ReadLanguageQueryHandler(_languageQuerier.Object);
    _searchHandler = new SearchLanguagesQueryHandler(_languageQuerier.Object);
    _applicationContext.SetupGet(x => x.RealmId).Returns((RealmId?)null);
  }

  [Fact(DisplayName = "Read: it should return the language matching the requested criteria.")]
  public async Task Given_MatchingId_When_Read_Then_Returned()
  {
    Guid id = Guid.NewGuid();
    LanguageDto dto = new() { Id = id };
    _languageQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync(dto);

    LanguageDto? result = await _readHandler.HandleAsync(new ReadLanguageQuery(id, Locale: null, IsDefault: false), _cancellationToken);

    Assert.Same(dto, result);
  }

  [Fact(DisplayName = "Read: it should throw TooManyResultsException when criteria match different languages.")]
  public async Task Given_MultipleMatches_When_Read_Then_TooManyResultsException()
  {
    Guid id = Guid.NewGuid();
    _languageQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync(new LanguageDto { Id = id });
    _languageQuerier.Setup(x => x.ReadAsync("fr", _cancellationToken)).ReturnsAsync(new LanguageDto { Id = Guid.NewGuid() });

    await Assert.ThrowsAsync<TooManyResultsException<LanguageDto>>(
      () => _readHandler.HandleAsync(new ReadLanguageQuery(id, Locale: "fr", IsDefault: false), _cancellationToken));
  }

  [Fact(DisplayName = "Search: it should validate and return search results.")]
  public async Task Given_ValidPayload_When_Search_Then_ResultsReturned()
  {
    SearchLanguagesPayload payload = new();
    SearchResults<LanguageDto> expected = new([new LanguageDto { Id = Guid.NewGuid() }], 1);
    _languageQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchResults<LanguageDto> result = await _searchHandler.HandleAsync(new SearchLanguagesQuery(payload), _cancellationToken);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "Search: it should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_Search_Then_ValidationException()
  {
    SearchLanguagesPayload payload = new() { Offset = -1 };

    await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _searchHandler.HandleAsync(new SearchLanguagesQuery(payload), _cancellationToken));
  }
}
