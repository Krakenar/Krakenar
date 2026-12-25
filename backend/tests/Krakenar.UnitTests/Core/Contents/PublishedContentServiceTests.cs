using Bogus;
using Krakenar.Contracts;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core.Contents.Queries;
using Krakenar.Core.Cqrs;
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

  [Fact(DisplayName = "ReadAsync: it should execute ReadPublishedContentQuery by identifier.")]
  public async Task Given_IdAndToken_When_ReadAsync_Then_QueryExecuted()
  {
    Guid id = _faker.Random.Guid();
    PublishedContentDto expected = CreatePublishedContent(id);
    using CancellationTokenSource cts = new();

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id && q.Key == null), cts.Token))
      .ReturnsAsync(expected);

    PublishedContentDto? result = await _service.ReadAsync(id, key: null, new RequestOptions(cts.Token));

    Assert.Same(expected, result);
    Assert.Equal(id, result!.Id);
    Assert.NotNull(result.Invariant);
    Assert.Equal(expected.Invariant!.UniqueName, result.Invariant.UniqueName);
    Assert.Single(result.Locales);
    _queryBus.Verify(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id && q.Key == null), cts.Token), Times.Once);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadPublishedContentQuery by key.")]
  public async Task Given_KeyAndToken_When_ReadAsync_Then_QueryExecuted()
  {
    PublishedContentKey key = new("page", "about", Language: null);
    PublishedContentDto expected = CreatePublishedContent(_faker.Random.Guid());
    using CancellationTokenSource cts = new();

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == null && q.Key == key), cts.Token))
      .ReturnsAsync(expected);

    PublishedContentDto? result = await _service.ReadAsync(id: null, key, new RequestOptions(cts.Token));

    Assert.Same(expected, result);
    _queryBus.Verify(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == null && q.Key == key), cts.Token), Times.Once);
  }

  [Fact(DisplayName = "ReadAsync: it should execute ReadPublishedContentQuery with both identifier and key.")]
  public async Task Given_IdAndKey_When_ReadAsync_Then_QueryExecuted()
  {
    Guid id = _faker.Random.Guid();
    PublishedContentKey key = new("article", "clean-architecture", "en");
    PublishedContentDto expected = CreatePublishedContent(id);

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id && q.Key == key), default))
      .ReturnsAsync(expected);

    PublishedContentDto? result = await _service.ReadAsync(id, key, default);

    Assert.Same(expected, result);
    _queryBus.Verify(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id && q.Key == key), default), Times.Once);
  }

  [Fact(DisplayName = "ReadAsync: it should use the default arguments when the interface omits them.")]
  public async Task Given_InterfaceWithoutArguments_When_ReadAsync_Then_DefaultsUsed()
  {
    IPublishedContentService service = _service;
    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == null && q.Key == null), default))
      .ReturnsAsync((PublishedContentDto?)null);

    PublishedContentDto? result = await service.ReadAsync();

    Assert.Null(result);
    _queryBus.Verify(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == null && q.Key == null), default), Times.Once);
  }

  [Fact(DisplayName = "ReadAsync: it should use the default cancellation token when options are omitted.")]
  public async Task Given_InterfaceWithoutOptions_When_ReadAsync_Then_DefaultTokenUsed()
  {
    Guid id = _faker.Random.Guid();
    PublishedContentDto expected = CreatePublishedContent(id);
    IPublishedContentService service = _service;

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id && q.Key == null), default))
      .ReturnsAsync(expected);

    PublishedContentDto? result = await service.ReadAsync(id);

    Assert.Same(expected, result);
    _queryBus.Verify(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id && q.Key == null), default), Times.Once);
  }

  [Fact(DisplayName = "ReadAsync: it should return null when the query finds no published content.")]
  public async Task Given_NotFound_When_ReadAsync_Then_NullReturned()
  {
    Guid id = _faker.Random.Guid();
    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id && q.Key == null), default))
      .ReturnsAsync((PublishedContentDto?)null);

    PublishedContentDto? result = await _service.ReadAsync(id, key: null, default);

    Assert.Null(result);
  }

  [Fact(DisplayName = "ReadAsync: it should query Guid.Empty.")]
  public async Task Given_EmptyId_When_ReadAsync_Then_QueryExecuted()
  {
    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == Guid.Empty && q.Key == null), default))
      .ReturnsAsync((PublishedContentDto?)null);

    PublishedContentDto? result = await _service.ReadAsync(Guid.Empty, key: null, default);

    Assert.Null(result);
    _queryBus.Verify(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == Guid.Empty && q.Key == null), default), Times.Once);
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

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id && q.Key == null), default))
      .ReturnsAsync(expected);

    PublishedContentDto? result = await _service.ReadAsync(id, key: null, default);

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

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id && q.Key == null), default))
      .ReturnsAsync(expected);

    PublishedContentDto? result = await _service.ReadAsync(id, key: null, default);

    Assert.Same(expected, result);
    Assert.Null(result!.Invariant);
    Assert.Equal("accueil", Assert.Single(result.Locales).UniqueName);
  }

  [Fact(DisplayName = "ReadAsync: it should propagate the query bus exception.")]
  public async Task Given_QueryBusFailure_When_ReadAsync_Then_ExceptionPropagated()
  {
    Guid id = _faker.Random.Guid();
    InvalidOperationException expected = new("query failed");
    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id && q.Key == null), default))
      .ThrowsAsync(expected);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _service.ReadAsync(id, key: null, default));

    Assert.Same(expected, exception);
  }

  [Fact(DisplayName = "ReadAsync: it should propagate cancellation from the query bus.")]
  public async Task Given_CancelledToken_When_ReadAsync_Then_OperationCanceledException()
  {
    Guid id = _faker.Random.Guid();
    using CancellationTokenSource cts = new();
    cts.Cancel();

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id && q.Key == null), cts.Token))
      .ThrowsAsync(new OperationCanceledException(cts.Token));

    OperationCanceledException exception = await Assert.ThrowsAsync<OperationCanceledException>(
      () => _service.ReadAsync(id, key: null, new RequestOptions(cts.Token)));

    Assert.Equal(cts.Token, exception.CancellationToken);
    _queryBus.Verify(x => x.ExecuteAsync(It.Is<ReadPublishedContentQuery>(q => q.Id == id && q.Key == null), cts.Token), Times.Once);
  }

  [Fact(DisplayName = "SearchAsync: it should execute SearchPublishedContentsQuery.")]
  public async Task Given_PayloadAndToken_When_SearchAsync_Then_QueryExecuted()
  {
    SearchPublishedContentsPayload payload = new()
    {
      ContentTypeId = _faker.Random.Guid(),
      LanguageId = _faker.Random.Guid(),
      Ids = [_faker.Random.Guid()],
      Search = new TextSearch([_faker.Random.String2(8)], SearchMode.Any),
      Sort = [new SortOption<PublishedContentSort>(PublishedContentSort.UniqueName, SortDirection.Descending)],
      Offset = 1,
      Limit = 10
    };
    SearchResults<PublishedContentLocaleDto> expected = new(
    [
      new PublishedContentLocaleDto
      {
        UniqueName = "about",
        DisplayName = "About",
        Version = 2,
        PublishedBy = new ActorDto { DisplayName = "admin" },
        PublishedOn = DateTime.UtcNow
      }
    ], 1);
    using CancellationTokenSource cts = new();

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchPublishedContentsQuery>(q => q.Payload == payload), cts.Token))
      .ReturnsAsync(expected);

    SearchResults<PublishedContentLocaleDto> result = await _service.SearchAsync(payload, new RequestOptions(cts.Token));

    Assert.Same(expected, result);
    Assert.Equal(1, result.Total);
    Assert.Equal("about", Assert.Single(result.Items).UniqueName);
    _queryBus.Verify(x => x.ExecuteAsync(It.Is<SearchPublishedContentsQuery>(q => q.Payload == payload), cts.Token), Times.Once);
  }

  [Fact(DisplayName = "SearchAsync: it should use the default cancellation token when options are omitted.")]
  public async Task Given_InterfaceWithoutOptions_When_SearchAsync_Then_DefaultTokenUsed()
  {
    SearchPublishedContentsPayload payload = new() { Limit = 10 };
    SearchResults<PublishedContentLocaleDto> expected = new([], 0);
    IPublishedContentService service = _service;

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchPublishedContentsQuery>(q => q.Payload == payload), default))
      .ReturnsAsync(expected);

    SearchResults<PublishedContentLocaleDto> result = await service.SearchAsync(payload);

    Assert.Same(expected, result);
    _queryBus.Verify(x => x.ExecuteAsync(It.Is<SearchPublishedContentsQuery>(q => q.Payload == payload), default), Times.Once);
  }

  [Fact(DisplayName = "SearchAsync: it should return an empty search result.")]
  public async Task Given_NoMatch_When_SearchAsync_Then_EmptyResultsReturned()
  {
    SearchPublishedContentsPayload payload = new() { Limit = 10 };
    SearchResults<PublishedContentLocaleDto> expected = new([], 0);

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchPublishedContentsQuery>(q => q.Payload == payload), default))
      .ReturnsAsync(expected);

    SearchResults<PublishedContentLocaleDto> result = await _service.SearchAsync(payload, default);

    Assert.Same(expected, result);
    Assert.Equal(0, result.Total);
    Assert.Empty(result.Items);
  }

  [Fact(DisplayName = "SearchAsync: it should propagate the query bus exception.")]
  public async Task Given_SearchQueryBusFailure_When_SearchAsync_Then_ExceptionPropagated()
  {
    SearchPublishedContentsPayload payload = new() { Limit = 10 };
    InvalidOperationException expected = new("search failed");
    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchPublishedContentsQuery>(q => q.Payload == payload), default))
      .ThrowsAsync(expected);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _service.SearchAsync(payload, default));

    Assert.Same(expected, exception);
  }

  [Fact(DisplayName = "SearchAsync: it should propagate cancellation from the query bus.")]
  public async Task Given_CancelledToken_When_SearchAsync_Then_OperationCanceledException()
  {
    SearchPublishedContentsPayload payload = new() { Limit = 10 };
    using CancellationTokenSource cts = new();
    cts.Cancel();

    _queryBus.Setup(x => x.ExecuteAsync(It.Is<SearchPublishedContentsQuery>(q => q.Payload == payload), cts.Token))
      .ThrowsAsync(new OperationCanceledException(cts.Token));

    OperationCanceledException exception = await Assert.ThrowsAsync<OperationCanceledException>(
      () => _service.SearchAsync(payload, new RequestOptions(cts.Token)));

    Assert.Equal(cts.Token, exception.CancellationToken);
    _queryBus.Verify(x => x.ExecuteAsync(It.Is<SearchPublishedContentsQuery>(q => q.Payload == payload), cts.Token), Times.Once);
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
