using Bogus;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Contents.Queries;
using Logitar.CQRS;
using Moq;

namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class PublishedContentServiceTests
{
  private readonly Faker _faker = new();
  private readonly Mock<IQueryBus> _queryBus = new();
  private readonly PublishedContentService _service;

  public PublishedContentServiceTests()
  {
    _service = new PublishedContentService(_queryBus.Object);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadPublishedContentQuery.")]
  public async Task Given_IdAndToken_When_ReadAsync_Then_QueryExecuted()
  {
    Guid id = _faker.Random.Guid();
    PublishedContentDto expected = CreatePublishedContent(id);
    using CancellationTokenSource cts = new();

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id), cts.Token))
      .ReturnsAsync(expected);

    PublishedContentDto? result = await _service.ReadAsync(id, cts.Token);

    Assert.Same(expected, result);
    Assert.Equal(id, result!.Id);
    Assert.NotNull(result.Invariant);
    Assert.Equal(expected.Invariant!.UniqueName, result.Invariant.UniqueName);
    Assert.Single(result.Locales);
    _queryBus.Verify(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id), cts.Token), Times.Once);
  }

  [Fact(DisplayName = "ReadAsync: it should use the default cancellation token when the interface omits one.")]
  public async Task Given_InterfaceWithoutToken_When_ReadAsync_Then_DefaultTokenUsed()
  {
    Guid id = _faker.Random.Guid();
    PublishedContentDto expected = CreatePublishedContent(id);
    IPublishedContentService service = _service;

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id), default))
      .ReturnsAsync(expected);

    PublishedContentDto? result = await service.ReadAsync(id);

    Assert.Same(expected, result);
    _queryBus.Verify(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id), default), Times.Once);
  }

  [Fact(DisplayName = "ReadAsync: it should return null when the query finds no published content.")]
  public async Task Given_NotFound_When_ReadAsync_Then_NullReturned()
  {
    Guid id = _faker.Random.Guid();
    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id), default))
      .ReturnsAsync((PublishedContentDto?)null);

    PublishedContentDto? result = await _service.ReadAsync(id, default);

    Assert.Null(result);
  }

  [Fact(DisplayName = "ReadAsync: it should query Guid.Empty.")]
  public async Task Given_EmptyId_When_ReadAsync_Then_QueryExecuted()
  {
    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == Guid.Empty), default))
      .ReturnsAsync((PublishedContentDto?)null);

    PublishedContentDto? result = await _service.ReadAsync(Guid.Empty, default);

    Assert.Null(result);
    _queryBus.Verify(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == Guid.Empty), default), Times.Once);
  }

  [Fact(DisplayName = "ReadAsync: it should return published content that has no locales.")]
  public async Task Given_InvariantOnly_When_ReadAsync_Then_EmptyLocalesReturned()
  {
    Guid id = _faker.Random.Guid();
    PublishedContentDto expected = new()
    {
      Id = id,
      Invariant = new PublishedContentLocaleDto
      {
        UniqueName = "home",
        DisplayName = "Home",
        Version = 1,
        PublishedBy = new ActorDto { DisplayName = "admin" },
        PublishedOn = DateTime.UtcNow
      }
    };

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id), default))
      .ReturnsAsync(expected);

    PublishedContentDto? result = await _service.ReadAsync(id, default);

    Assert.Same(expected, result);
    Assert.Empty(result!.Locales);
    Assert.NotNull(result.Invariant);
    Assert.Equal("home", result.Invariant.UniqueName);
  }

  [Fact(DisplayName = "ReadAsync: it should return published content that has no invariant.")]
  public async Task Given_LocalesOnly_When_ReadAsync_Then_NullInvariantReturned()
  {
    Guid id = _faker.Random.Guid();
    PublishedContentDto expected = new()
    {
      Id = id,
      Invariant = null,
      Locales =
      [
        new PublishedContentLocaleDto
        {
          UniqueName = "accueil",
          Version = 1,
          PublishedOn = DateTime.UtcNow
        }
      ]
    };

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id), default))
      .ReturnsAsync(expected);

    PublishedContentDto? result = await _service.ReadAsync(id, default);

    Assert.Same(expected, result);
    Assert.Null(result!.Invariant);
    Assert.Equal("accueil", Assert.Single(result.Locales).UniqueName);
  }

  [Fact(DisplayName = "ReadAsync: it should propagate the query bus exception.")]
  public async Task Given_QueryBusFailure_When_ReadAsync_Then_ExceptionPropagated()
  {
    Guid id = _faker.Random.Guid();
    InvalidOperationException expected = new("query failed");
    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id), default))
      .ThrowsAsync(expected);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _service.ReadAsync(id, default));

    Assert.Same(expected, exception);
  }

  [Fact(DisplayName = "ReadAsync: it should propagate cancellation from the query bus.")]
  public async Task Given_CancelledToken_When_ReadAsync_Then_OperationCanceledException()
  {
    Guid id = _faker.Random.Guid();
    using CancellationTokenSource cts = new();
    cts.Cancel();

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id), cts.Token))
      .ThrowsAsync(new OperationCanceledException(cts.Token));

    OperationCanceledException exception = await Assert.ThrowsAsync<OperationCanceledException>(
      () => _service.ReadAsync(id, cts.Token));

    Assert.Equal(cts.Token, exception.CancellationToken);
    _queryBus.Verify(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id), cts.Token), Times.Once);
  }

  private PublishedContentDto CreatePublishedContent(Guid id)
  {
    return new PublishedContentDto
    {
      Id = id,
      Invariant = new PublishedContentLocaleDto
      {
        UniqueName = _faker.Internet.DomainWord(),
        DisplayName = _faker.Commerce.ProductName(),
        Description = _faker.Lorem.Sentence(),
        FieldValues = { [_faker.Random.Guid()] = _faker.Lorem.Word() },
        Version = _faker.Random.Long(1, 20),
        PublishedBy = new ActorDto { Id = _faker.Random.Guid(), DisplayName = _faker.Internet.UserName() },
        PublishedOn = DateTime.UtcNow
      },
      Locales =
      [
        new PublishedContentLocaleDto
        {
          UniqueName = _faker.Internet.DomainWord(),
          DisplayName = _faker.Commerce.ProductName(),
          Version = 2,
          PublishedBy = new ActorDto { DisplayName = "editor" },
          PublishedOn = DateTime.UtcNow
        }
      ]
    };
  }
}
