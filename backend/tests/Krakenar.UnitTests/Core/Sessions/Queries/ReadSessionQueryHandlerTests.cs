using Bogus;
using Krakenar.Contracts.Sessions;
using Moq;

namespace Krakenar.Core.Sessions.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class ReadSessionQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<ISessionQuerier> _sessionQuerier = new();
  private readonly ReadSessionQueryHandler _handler;

  public ReadSessionQueryHandlerTests()
  {
    _cancellationToken = default;
    _handler = new ReadSessionQueryHandler(_sessionQuerier.Object);
  }

  [Fact(DisplayName = "It should return the session when it exists.")]
  public async Task Given_ExistingId_When_HandleAsync_Then_Session()
  {
    Guid id = _faker.Random.Guid();
    SessionDto dto = new() { Id = id };
    _sessionQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync(dto);

    SessionDto? result = await _handler.HandleAsync(new ReadSessionQuery(id), _cancellationToken);

    Assert.Same(dto, result);
  }

  [Fact(DisplayName = "It should return null when the session is missing.")]
  public async Task Given_MissingId_When_HandleAsync_Then_Null()
  {
    Guid id = _faker.Random.Guid();
    _sessionQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync((SessionDto?)null);

    Assert.Null(await _handler.HandleAsync(new ReadSessionQuery(id), _cancellationToken));
  }
}
