using Bogus;
using Krakenar.Contracts.Contents;
using Moq;

namespace Krakenar.Core.Contents.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class ReadContentQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IContentQuerier> _contentQuerier = new();
  private readonly ReadContentQueryHandler _handler;

  public ReadContentQueryHandlerTests()
  {
    _cancellationToken = default;
    _handler = new ReadContentQueryHandler(_contentQuerier.Object);
  }

  [Fact(DisplayName = "It should return the content found by identifier.")]
  public async Task Given_Found_When_HandleAsync_Then_ContentReturned()
  {
    Guid id = _faker.Random.Guid();
    ContentDto expected = new() { Id = id };
    _contentQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync(expected);

    ContentDto? content = await _handler.HandleAsync(new ReadContentQuery(id), _cancellationToken);

    Assert.Same(expected, content);
    _contentQuerier.Verify(x => x.ReadAsync(id, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should return null when the content is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_NullReturned()
  {
    Guid id = _faker.Random.Guid();
    _contentQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync((ContentDto?)null);

    ContentDto? content = await _handler.HandleAsync(new ReadContentQuery(id), _cancellationToken);

    Assert.Null(content);
  }

  [Fact(DisplayName = "It should accept Guid.Empty.")]
  public async Task Given_EmptyId_When_HandleAsync_Then_Queried()
  {
    _contentQuerier.Setup(x => x.ReadAsync(Guid.Empty, _cancellationToken)).ReturnsAsync((ContentDto?)null);

    ContentDto? content = await _handler.HandleAsync(new ReadContentQuery(Guid.Empty), _cancellationToken);

    Assert.Null(content);
    _contentQuerier.Verify(x => x.ReadAsync(Guid.Empty, _cancellationToken), Times.Once);
  }
}
