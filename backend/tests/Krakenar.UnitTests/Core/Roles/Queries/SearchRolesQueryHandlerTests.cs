using Bogus;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;
using Krakenar.Core.Validation;
using Moq;

namespace Krakenar.Core.Roles.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class SearchRolesQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IRoleQuerier> _roleQuerier = new();
  private readonly SearchRolesQueryHandler _handler;

  public SearchRolesQueryHandlerTests()
  {
    _cancellationToken = default;
    _handler = new SearchRolesQueryHandler(_roleQuerier.Object);
  }

  [Fact(DisplayName = "It should search roles.")]
  public async Task Given_Payload_When_HandleAsync_Then_Searched()
  {
    SearchRolesPayload payload = new()
    {
      Ids = [_faker.Random.Guid()],
      Search = new TextSearch([_faker.Random.String2(8)], SearchMode.Any),
      Sort = [new SortOption<RoleSort>(RoleSort.UniqueName, SortDirection.Descending)],
      Offset = _faker.Random.Int(0, 10),
      Limit = _faker.Random.Int(1, SearchValidator<RoleSort>.MaximumLimit)
    };
    SearchResults<RoleDto> expected = new(
    [
      new RoleDto
      {
        Id = _faker.Random.Guid(),
        UniqueName = _faker.Internet.UserName(),
        DisplayName = _faker.Commerce.Department()
      }
    ]);
    _roleQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchResults<RoleDto> results = await _handler.HandleAsync(new SearchRolesQuery(payload), _cancellationToken);

    Assert.Same(expected, results);
    _roleQuerier.Verify(x => x.SearchAsync(payload, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is not valid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    SearchRolesPayload payload = new()
    {
      Limit = SearchValidator<RoleSort>.MaximumLimit + 1
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new SearchRolesQuery(payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "InclusiveBetweenValidator" && e.PropertyName == "Limit");
    _roleQuerier.Verify(x => x.SearchAsync(It.IsAny<SearchRolesPayload>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should accept a limit of zero.")]
  public async Task Given_ZeroLimit_When_HandleAsync_Then_Searched()
  {
    SearchRolesPayload payload = new()
    {
      Limit = 0
    };
    SearchResults<RoleDto> expected = new();
    _roleQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchResults<RoleDto> results = await _handler.HandleAsync(new SearchRolesQuery(payload), _cancellationToken);

    Assert.Same(expected, results);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should reject a null payload.")]
  public async Task Given_NullPayload_When_HandleAsync_Then_InvalidOperationException()
  {
    var exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new SearchRolesQuery(null!), _cancellationToken));

    Assert.Equal("Cannot pass a null model to Validate/ValidateAsync. The root model must be non-null.", exception.Message);
  }
}
