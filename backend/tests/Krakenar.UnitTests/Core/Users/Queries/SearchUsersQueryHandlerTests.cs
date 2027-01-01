using Bogus;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Users;
using Krakenar.Core.Validation;
using Moq;

namespace Krakenar.Core.Users.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class SearchUsersQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IUserQuerier> _userQuerier = new();
  private readonly SearchUsersQueryHandler _handler;

  public SearchUsersQueryHandlerTests()
  {
    _cancellationToken = default;
    _handler = new SearchUsersQueryHandler(_userQuerier.Object);
  }

  [Fact(DisplayName = "It should search users.")]
  public async Task Given_Payload_When_HandleAsync_Then_Searched()
  {
    SearchUsersPayload payload = new()
    {
      Ids = [_faker.Random.Guid()],
      Search = new TextSearch([_faker.Random.String2(8)], SearchMode.Any),
      Sort = [new SortOption<UserSort>(UserSort.UniqueName, SortDirection.Descending)],
      Offset = _faker.Random.Int(0, 10),
      Limit = _faker.Random.Int(1, SearchValidator<UserSort>.MaximumLimit),
      HasPassword = true,
      IsConfirmed = false,
      RoleId = _faker.Random.Guid()
    };
    SearchResults<UserDto> expected = new(
    [
      new UserDto
      {
        Id = _faker.Random.Guid(),
        UniqueName = _faker.Internet.UserName(),
        FirstName = _faker.Name.FirstName()
      }
    ]);
    _userQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchResults<UserDto> results = await _handler.HandleAsync(new SearchUsersQuery(payload), _cancellationToken);

    Assert.Same(expected, results);
    _userQuerier.Verify(x => x.SearchAsync(payload, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw ValidationException when the payload is not valid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    SearchUsersPayload payload = new()
    {
      Limit = SearchValidator<UserSort>.MaximumLimit + 1
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new SearchUsersQuery(payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "InclusiveBetweenValidator" && e.PropertyName == "Limit");
    _userQuerier.Verify(x => x.SearchAsync(It.IsAny<SearchUsersPayload>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should reject duplicate sort fields.")]
  public async Task Given_DuplicateSort_When_HandleAsync_Then_ValidationException()
  {
    SearchUsersPayload payload = new()
    {
      Sort =
      [
        new SortOption<UserSort>(UserSort.UniqueName),
        new SortOption<UserSort>(UserSort.UniqueName)
      ]
    };

    var exception = await Assert.ThrowsAsync<FluentValidation.ValidationException>(
      () => _handler.HandleAsync(new SearchUsersQuery(payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "UniqueSortValidator" && e.PropertyName == "Sort");
    _userQuerier.Verify(x => x.SearchAsync(It.IsAny<SearchUsersPayload>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should accept a limit of zero.")]
  public async Task Given_ZeroLimit_When_HandleAsync_Then_Searched()
  {
    SearchUsersPayload payload = new()
    {
      Limit = 0
    };
    SearchResults<UserDto> expected = new();
    _userQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchResults<UserDto> results = await _handler.HandleAsync(new SearchUsersQuery(payload), _cancellationToken);

    Assert.Same(expected, results);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should reject a null payload.")]
  public async Task Given_NullPayload_When_HandleAsync_Then_InvalidOperationException()
  {
    var exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new SearchUsersQuery(null!), _cancellationToken));

    Assert.Equal("Cannot pass a null model to Validate/ValidateAsync. The root model must be non-null.", exception.Message);
  }
}
