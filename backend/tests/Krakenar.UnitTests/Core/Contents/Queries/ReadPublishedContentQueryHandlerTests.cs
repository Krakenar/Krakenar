using Bogus;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Moq;

namespace Krakenar.Core.Contents.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class ReadPublishedContentQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IPublishedContentQuerier> _publishedContentQuerier = new();
  private readonly ReadPublishedContentQueryHandler _handler;

  public ReadPublishedContentQueryHandlerTests()
  {
    _handler = new ReadPublishedContentQueryHandler(_publishedContentQuerier.Object);
    _publishedContentQuerier.Setup(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync((PublishedContentDto?)null);
  }

  [Fact(DisplayName = "It should return the published content found by identifier.")]
  public async Task Given_Found_When_HandleAsync_Then_PublishedContentReturned()
  {
    Guid id = _faker.Random.Guid();
    PublishedContentDto expected = CreatePublishedContent(id);
    _publishedContentQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync(expected);

    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(id), _cancellationToken);

    Assert.Same(expected, content);
    Assert.Equal(id, content!.Id);
    Assert.NotNull(content.Invariant);
    Assert.Equal(expected.Invariant!.UniqueName, content.Invariant.UniqueName);
    Assert.Equal(expected.Invariant.DisplayName, content.Invariant.DisplayName);
    Assert.Equal(expected.Invariant.Description, content.Invariant.Description);
    Assert.Equal(expected.Invariant.FieldValues, content.Invariant.FieldValues);
    Assert.Equal(expected.Invariant.Version, content.Invariant.Version);
    Assert.Equal(expected.Invariant.PublishedBy, content.Invariant.PublishedBy);
    Assert.Equal(expected.Invariant.PublishedOn, content.Invariant.PublishedOn);
    PublishedContentLocaleDto locale = Assert.Single(content.Locales);
    Assert.Equal(expected.Locales[0].UniqueName, locale.UniqueName);
    _publishedContentQuerier.Verify(x => x.ReadAsync(id, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should return null when the published content is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_NullReturned()
  {
    Guid id = _faker.Random.Guid();

    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(id), _cancellationToken);

    Assert.Null(content);
    _publishedContentQuerier.Verify(x => x.ReadAsync(id, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should accept Guid.Empty.")]
  public async Task Given_EmptyId_When_HandleAsync_Then_Queried()
  {
    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(Guid.Empty), _cancellationToken);

    Assert.Null(content);
    _publishedContentQuerier.Verify(x => x.ReadAsync(Guid.Empty, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should return published content that has no locales.")]
  public async Task Given_InvariantOnly_When_HandleAsync_Then_EmptyLocalesReturned()
  {
    Guid id = _faker.Random.Guid();
    PublishedContentDto expected = new()
    {
      Id = id,
      Invariant = new PublishedContentLocaleDto
      {
        UniqueName = "home",
        Version = 1,
        PublishedOn = DateTime.UtcNow
      }
    };
    _publishedContentQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync(expected);

    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(id), _cancellationToken);

    Assert.Same(expected, content);
    Assert.Empty(content!.Locales);
    Assert.NotNull(content.Invariant);
    Assert.Equal("home", content.Invariant.UniqueName);
  }

  [Fact(DisplayName = "It should return published content that has no invariant.")]
  public async Task Given_LocalesOnly_When_HandleAsync_Then_NullInvariantReturned()
  {
    Guid id = _faker.Random.Guid();
    PublishedContentDto expected = new()
    {
      Id = id,
      Invariant = null,
      Locales = [new PublishedContentLocaleDto { UniqueName = "accueil", Version = 1 }]
    };
    _publishedContentQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync(expected);

    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(id), _cancellationToken);

    Assert.Same(expected, content);
    Assert.Null(content!.Invariant);
    Assert.Equal("accueil", Assert.Single(content.Locales).UniqueName);
  }

  [Fact(DisplayName = "It should forward the cancellation token to the querier.")]
  public async Task Given_CancellationToken_When_HandleAsync_Then_TokenForwarded()
  {
    using CancellationTokenSource cts = new();
    Guid id = _faker.Random.Guid();
    PublishedContentDto expected = CreatePublishedContent(id);
    _publishedContentQuerier.Setup(x => x.ReadAsync(id, cts.Token)).ReturnsAsync(expected);

    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(id), cts.Token);

    Assert.Same(expected, content);
    _publishedContentQuerier.Verify(x => x.ReadAsync(id, cts.Token), Times.Once);
    _publishedContentQuerier.Verify(x => x.ReadAsync(id, default), Times.Never);
  }

  [Fact(DisplayName = "It should propagate the querier exception.")]
  public async Task Given_QuerierFailure_When_HandleAsync_Then_ExceptionPropagated()
  {
    Guid id = _faker.Random.Guid();
    InvalidOperationException expected = new("querier failed");
    _publishedContentQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ThrowsAsync(expected);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new ReadPublishedContentQuery(id), _cancellationToken));

    Assert.Same(expected, exception);
  }

  [Fact(DisplayName = "It should propagate cancellation from the querier.")]
  public async Task Given_CancelledToken_When_HandleAsync_Then_OperationCanceledException()
  {
    using CancellationTokenSource cts = new();
    cts.Cancel();
    Guid id = _faker.Random.Guid();
    _publishedContentQuerier.Setup(x => x.ReadAsync(id, cts.Token))
      .ThrowsAsync(new OperationCanceledException(cts.Token));

    OperationCanceledException exception = await Assert.ThrowsAsync<OperationCanceledException>(
      () => _handler.HandleAsync(new ReadPublishedContentQuery(id), cts.Token));

    Assert.Equal(cts.Token, exception.CancellationToken);
    _publishedContentQuerier.Verify(x => x.ReadAsync(id, cts.Token), Times.Once);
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
