using Bogus;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core.Validation;
using Moq;

namespace Krakenar.Core.Contents.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class SearchContentTypesQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IContentTypeQuerier> _contentTypeQuerier = new();
  private readonly SearchContentTypesQueryHandler _handler;

  public SearchContentTypesQueryHandlerTests()
  {
    _cancellationToken = default;
    _handler = new SearchContentTypesQueryHandler(_contentTypeQuerier.Object);
  }

  [Fact(DisplayName = "It should search content types.")]
  public async Task Given_Payload_When_HandleAsync_Then_Searched()
  {
    SearchContentTypesPayload payload = new()
    {
      IsInvariant = true,
      Ids = [_faker.Random.Guid()],
      Search = new TextSearch([_faker.Random.String2(8)], SearchMode.Any),
      Sort = [new SortOption<ContentTypeSort>(ContentTypeSort.UniqueName, SortDirection.Descending)],
      Offset = _faker.Random.Int(0, 10),
      Limit = _faker.Random.Int(1, SearchValidator<ContentTypeSort>.MaximumLimit)
    };
    SearchResults<ContentTypeDto> expected = new(
    [
      new ContentTypeDto
      {
        Id = _faker.Random.Guid(),
        UniqueName = _faker.Internet.UserName(),
        IsInvariant = true,
        DisplayName = _faker.Commerce.Department()
      }
    ]);
    _contentTypeQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchResults<ContentTypeDto> results = await _handler.HandleAsync(new SearchContentTypesQuery(payload), _cancellationToken);

    Assert.Same(expected, results);
    _contentTypeQuerier.Verify(x => x.SearchAsync(payload, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is not valid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    SearchContentTypesPayload payload = new()
    {
      Limit = SearchValidator<ContentTypeSort>.MaximumLimit + 1
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new SearchContentTypesQuery(payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "InclusiveBetweenValidator" && e.PropertyName == "Limit");
    _contentTypeQuerier.Verify(x => x.SearchAsync(It.IsAny<SearchContentTypesPayload>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should accept a limit of zero.")]
  public async Task Given_ZeroLimit_When_HandleAsync_Then_Searched()
  {
    SearchContentTypesPayload payload = new()
    {
      Limit = 0
    };
    SearchResults<ContentTypeDto> expected = new();
    _contentTypeQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchResults<ContentTypeDto> results = await _handler.HandleAsync(new SearchContentTypesQuery(payload), _cancellationToken);

    Assert.Same(expected, results);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should reject a null payload.")]
  public async Task Given_NullPayload_When_HandleAsync_Then_InvalidOperationException()
  {
    var exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new SearchContentTypesQuery(null!), _cancellationToken));

    Assert.Equal("Cannot pass a null model to Validate/ValidateAsync. The root model must be non-null.", exception.Message);
  }
}
