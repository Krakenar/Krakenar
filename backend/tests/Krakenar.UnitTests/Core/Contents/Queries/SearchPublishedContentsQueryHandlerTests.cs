using Bogus;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core.Validation;
using Moq;

namespace Krakenar.Core.Contents.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class SearchPublishedContentsQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IPublishedContentQuerier> _publishedContentQuerier = new();
  private readonly SearchPublishedContentsQueryHandler _handler;

  public SearchPublishedContentsQueryHandlerTests()
  {
    _cancellationToken = default;
    _handler = new SearchPublishedContentsQueryHandler(_publishedContentQuerier.Object);
  }

  [Fact(DisplayName = "It should search published contents.")]
  public async Task Given_Payload_When_HandleAsync_Then_Searched()
  {
    SearchPublishedContentsPayload payload = new()
    {
      ContentTypeId = _faker.Random.Guid(),
      LanguageId = _faker.Random.Guid(),
      Ids = [_faker.Random.Guid()],
      Search = new TextSearch([_faker.Random.String2(8)], SearchMode.Any),
      Sort = [new SortOption<PublishedContentSort>(PublishedContentSort.UniqueName, SortDirection.Descending)],
      Offset = _faker.Random.Int(0, 10),
      Limit = _faker.Random.Int(1, SearchValidator<PublishedContentSort>.MaximumLimit)
    };
    SearchResults<PublishedContentLocaleDto> expected = new(
    [
      new PublishedContentLocaleDto
      {
        UniqueName = _faker.Internet.DomainWord(),
        DisplayName = _faker.Commerce.ProductName(),
        Version = 2,
        PublishedOn = DateTime.UtcNow
      }
    ]);
    _publishedContentQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchResults<PublishedContentLocaleDto> results = await _handler.HandleAsync(new SearchPublishedContentsQuery(payload), _cancellationToken);

    Assert.Same(expected, results);
    _publishedContentQuerier.Verify(x => x.SearchAsync(payload, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is not valid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    SearchPublishedContentsPayload payload = new()
    {
      Limit = SearchValidator<PublishedContentSort>.MaximumLimit + 1
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new SearchPublishedContentsQuery(payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "InclusiveBetweenValidator" && e.PropertyName == "Limit");
    _publishedContentQuerier.Verify(x => x.SearchAsync(It.IsAny<SearchPublishedContentsPayload>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw ValidationException when the offset is negative.")]
  public async Task Given_NegativeOffset_When_HandleAsync_Then_ValidationException()
  {
    SearchPublishedContentsPayload payload = new()
    {
      Offset = -1,
      Limit = 10
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new SearchPublishedContentsQuery(payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "GreaterThanOrEqualValidator" && e.PropertyName == "Offset");
    _publishedContentQuerier.Verify(x => x.SearchAsync(It.IsAny<SearchPublishedContentsPayload>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should accept a limit of zero.")]
  public async Task Given_ZeroLimit_When_HandleAsync_Then_Searched()
  {
    SearchPublishedContentsPayload payload = new()
    {
      Limit = 0
    };
    SearchResults<PublishedContentLocaleDto> expected = new(total: 3);
    _publishedContentQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchResults<PublishedContentLocaleDto> results = await _handler.HandleAsync(new SearchPublishedContentsQuery(payload), _cancellationToken);

    Assert.Same(expected, results);
    Assert.Equal(3, results.Total);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should accept the maximum limit.")]
  public async Task Given_MaximumLimit_When_HandleAsync_Then_Searched()
  {
    SearchPublishedContentsPayload payload = new()
    {
      Limit = SearchValidator<PublishedContentSort>.MaximumLimit
    };
    SearchResults<PublishedContentLocaleDto> expected = new();
    _publishedContentQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchResults<PublishedContentLocaleDto> results = await _handler.HandleAsync(new SearchPublishedContentsQuery(payload), _cancellationToken);

    Assert.Same(expected, results);
    _publishedContentQuerier.Verify(x => x.SearchAsync(payload, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should reject a null payload.")]
  public async Task Given_NullPayload_When_HandleAsync_Then_InvalidOperationException()
  {
    var exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new SearchPublishedContentsQuery(null!), _cancellationToken));

    Assert.Equal("Cannot pass a null model to Validate/ValidateAsync. The root model must be non-null.", exception.Message);
  }

  [Fact(DisplayName = "It should forward the cancellation token to the querier.")]
  public async Task Given_CancellationToken_When_HandleAsync_Then_TokenForwarded()
  {
    using CancellationTokenSource cts = new();
    SearchPublishedContentsPayload payload = new() { Limit = 10 };
    SearchResults<PublishedContentLocaleDto> expected = new();
    _publishedContentQuerier.Setup(x => x.SearchAsync(payload, cts.Token)).ReturnsAsync(expected);

    SearchResults<PublishedContentLocaleDto> results = await _handler.HandleAsync(new SearchPublishedContentsQuery(payload), cts.Token);

    Assert.Same(expected, results);
    _publishedContentQuerier.Verify(x => x.SearchAsync(payload, cts.Token), Times.Once);
    _publishedContentQuerier.Verify(x => x.SearchAsync(payload, default), Times.Never);
  }

  [Fact(DisplayName = "It should propagate the querier exception.")]
  public async Task Given_QuerierFailure_When_HandleAsync_Then_ExceptionPropagated()
  {
    SearchPublishedContentsPayload payload = new() { Limit = 10 };
    InvalidOperationException expected = new("querier failed");
    _publishedContentQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ThrowsAsync(expected);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new SearchPublishedContentsQuery(payload), _cancellationToken));

    Assert.Same(expected, exception);
  }
}
