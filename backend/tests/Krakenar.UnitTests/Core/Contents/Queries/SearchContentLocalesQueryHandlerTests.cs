using Bogus;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core.Validation;
using Moq;

namespace Krakenar.Core.Contents.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class SearchContentLocalesQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IContentQuerier> _contentQuerier = new();
  private readonly SearchContentLocalesQueryHandler _handler;

  public SearchContentLocalesQueryHandlerTests()
  {
    _cancellationToken = default;
    _handler = new SearchContentLocalesQueryHandler(_contentQuerier.Object);
  }

  [Fact(DisplayName = "It should search content locales.")]
  public async Task Given_Payload_When_HandleAsync_Then_Searched()
  {
    SearchContentLocalesPayload payload = new()
    {
      ContentTypeId = _faker.Random.Guid(),
      LanguageId = _faker.Random.Guid(),
      Ids = [_faker.Random.Guid()],
      Search = new TextSearch([_faker.Random.String2(8)], SearchMode.Any),
      Sort = [new SortOption<ContentSort>(ContentSort.UniqueName, SortDirection.Descending)],
      Offset = _faker.Random.Int(0, 10),
      Limit = _faker.Random.Int(1, SearchValidator<ContentSort>.MaximumLimit)
    };
    SearchResults<ContentLocaleDto> expected = new(
    [
      new ContentLocaleDto
      {
        UniqueName = _faker.Internet.UserName(),
        DisplayName = _faker.Commerce.ProductName()
      }
    ]);
    _contentQuerier.Setup(x => x.SearchLocalesAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchResults<ContentLocaleDto> results = await _handler.HandleAsync(new SearchContentLocalesQuery(payload), _cancellationToken);

    Assert.Same(expected, results);
    _contentQuerier.Verify(x => x.SearchLocalesAsync(payload, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is not valid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    SearchContentLocalesPayload payload = new()
    {
      Limit = SearchValidator<ContentSort>.MaximumLimit + 1
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new SearchContentLocalesQuery(payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "InclusiveBetweenValidator" && e.PropertyName == "Limit");
    _contentQuerier.Verify(x => x.SearchLocalesAsync(It.IsAny<SearchContentLocalesPayload>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should accept a limit of zero.")]
  public async Task Given_ZeroLimit_When_HandleAsync_Then_Searched()
  {
    SearchContentLocalesPayload payload = new()
    {
      Limit = 0
    };
    SearchResults<ContentLocaleDto> expected = new();
    _contentQuerier.Setup(x => x.SearchLocalesAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchResults<ContentLocaleDto> results = await _handler.HandleAsync(new SearchContentLocalesQuery(payload), _cancellationToken);

    Assert.Same(expected, results);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should reject a null payload.")]
  public async Task Given_NullPayload_When_HandleAsync_Then_InvalidOperationException()
  {
    var exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new SearchContentLocalesQuery(null!), _cancellationToken));

    Assert.Equal("Cannot pass a null model to Validate/ValidateAsync. The root model must be non-null.", exception.Message);
  }
}
