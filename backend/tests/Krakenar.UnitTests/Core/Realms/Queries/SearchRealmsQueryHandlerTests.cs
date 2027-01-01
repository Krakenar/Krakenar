using Bogus;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Search;
using Krakenar.Core.Validation;
using Moq;

namespace Krakenar.Core.Realms.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class SearchRealmsQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IRealmQuerier> _realmQuerier = new();
  private readonly SearchRealmsQueryHandler _handler;

  public SearchRealmsQueryHandlerTests()
  {
    _cancellationToken = default;
    _handler = new SearchRealmsQueryHandler(_realmQuerier.Object);
  }

  [Fact(DisplayName = "It should search realms.")]
  public async Task Given_Payload_When_HandleAsync_Then_Searched()
  {
    SearchRealmsPayload payload = new()
    {
      Ids = [_faker.Random.Guid()],
      Search = new TextSearch([_faker.Random.String2(8)], SearchMode.Any),
      Sort = [new SortOption<RealmSort>(RealmSort.UniqueSlug, SortDirection.Descending)],
      Offset = _faker.Random.Int(0, 10),
      Limit = _faker.Random.Int(1, SearchValidator<RealmSort>.MaximumLimit)
    };
    SearchResults<RealmDto> expected = new(
    [
      new RealmDto
      {
        Id = _faker.Random.Guid(),
        UniqueSlug = _faker.Internet.DomainWord(),
        DisplayName = _faker.Company.CompanyName()
      }
    ]);
    _realmQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchResults<RealmDto> results = await _handler.HandleAsync(new SearchRealmsQuery(payload), _cancellationToken);

    Assert.Same(expected, results);
    _realmQuerier.Verify(x => x.SearchAsync(payload, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is not valid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    SearchRealmsPayload payload = new()
    {
      Limit = SearchValidator<RealmSort>.MaximumLimit + 1
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new SearchRealmsQuery(payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "InclusiveBetweenValidator" && e.PropertyName == "Limit");
    _realmQuerier.Verify(x => x.SearchAsync(It.IsAny<SearchRealmsPayload>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should accept a limit of zero.")]
  public async Task Given_ZeroLimit_When_HandleAsync_Then_Searched()
  {
    SearchRealmsPayload payload = new()
    {
      Limit = 0
    };
    SearchResults<RealmDto> expected = new();
    _realmQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchResults<RealmDto> results = await _handler.HandleAsync(new SearchRealmsQuery(payload), _cancellationToken);

    Assert.Same(expected, results);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should reject a null payload.")]
  public async Task Given_NullPayload_When_HandleAsync_Then_InvalidOperationException()
  {
    var exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new SearchRealmsQuery(null!), _cancellationToken));

    Assert.Equal("Cannot pass a null model to Validate/ValidateAsync. The root model must be non-null.", exception.Message);
  }
}
