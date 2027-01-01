using Bogus;
using Krakenar.Contracts;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Logitar;
using Moq;

namespace Krakenar.Core.Contents.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class ReadPublishedContentQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IPublishedContentQuerier> _publishedContentQuerier = new();
  private readonly ReadPublishedContentQueryHandler _handler;

  private readonly PublishedContentDto _about;
  private readonly PublishedContentDto _home;
  private readonly PublishedContentKey _aboutKey;
  private readonly PublishedContentKey _homeKey;

  public ReadPublishedContentQueryHandlerTests()
  {
    _cancellationToken = default;
    _handler = new ReadPublishedContentQueryHandler(_publishedContentQuerier.Object);
    _publishedContentQuerier.Setup(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync((PublishedContentDto?)null);
    _publishedContentQuerier.Setup(x => x.ReadAsync(It.IsAny<PublishedContentKey>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync((PublishedContentDto?)null);

    _about = CreatePublishedContent(_faker.Random.Guid(), "about");
    _home = CreatePublishedContent(_faker.Random.Guid(), "home");
    _aboutKey = new PublishedContentKey("page", "about", Language: null);
    _homeKey = new PublishedContentKey("page", "home", Language: null);

    _publishedContentQuerier.Setup(x => x.ReadAsync(_about.Id, _cancellationToken)).ReturnsAsync(_about);
    _publishedContentQuerier.Setup(x => x.ReadAsync(_home.Id, _cancellationToken)).ReturnsAsync(_home);
    _publishedContentQuerier.Setup(x => x.ReadAsync(_aboutKey, _cancellationToken)).ReturnsAsync(_about);
    _publishedContentQuerier.Setup(x => x.ReadAsync(_homeKey, _cancellationToken)).ReturnsAsync(_home);
  }

  [Fact(DisplayName = "It should return the published content found by identifier.")]
  public async Task Given_FoundById_When_HandleAsync_Then_PublishedContentReturned()
  {
    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(_about.Id, Key: null), _cancellationToken);

    Assert.Same(_about, content);
    Assert.Equal(_about.Id, content!.Id);
    Assert.NotNull(content.Invariant);
    Assert.Equal(_about.Invariant!.UniqueName, content.Invariant.UniqueName);
    Assert.Equal(_about.Invariant.DisplayName, content.Invariant.DisplayName);
    Assert.Equal(_about.Invariant.Description, content.Invariant.Description);
    Assert.Equal(_about.Invariant.FieldValues, content.Invariant.FieldValues);
    Assert.Equal(_about.Invariant.Version, content.Invariant.Version);
    Assert.Equal(_about.Invariant.PublishedBy, content.Invariant.PublishedBy);
    Assert.Equal(_about.Invariant.PublishedOn, content.Invariant.PublishedOn);
    PublishedContentLocaleDto locale = Assert.Single(content.Locales);
    Assert.Equal(_about.Locales[0].UniqueName, locale.UniqueName);
    _publishedContentQuerier.Verify(x => x.ReadAsync(_about.Id, _cancellationToken), Times.Once);
    _publishedContentQuerier.Verify(x => x.ReadAsync(It.IsAny<PublishedContentKey>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should return the published content found by key.")]
  public async Task Given_FoundByKey_When_HandleAsync_Then_PublishedContentReturned()
  {
    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(Id: null, _aboutKey), _cancellationToken);

    Assert.Same(_about, content);
    _publishedContentQuerier.Verify(x => x.ReadAsync(_aboutKey, _cancellationToken), Times.Once);
    _publishedContentQuerier.Verify(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should return null when the published content is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_NullReturned()
  {
    Guid id = _faker.Random.Guid();
    PublishedContentKey key = new("page", "missing", Language: null);

    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(id, key), _cancellationToken);

    Assert.Null(content);
    _publishedContentQuerier.Verify(x => x.ReadAsync(id, _cancellationToken), Times.Once);
    _publishedContentQuerier.Verify(x => x.ReadAsync(key, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should return null without querying when no criterion is provided.")]
  public async Task Given_NoCriterion_When_HandleAsync_Then_NullWithoutQuery()
  {
    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(Id: null, Key: null), _cancellationToken);

    Assert.Null(content);
    _publishedContentQuerier.Verify(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    _publishedContentQuerier.Verify(x => x.ReadAsync(It.IsAny<PublishedContentKey>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should accept Guid.Empty.")]
  public async Task Given_EmptyId_When_HandleAsync_Then_Queried()
  {
    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(Guid.Empty, Key: null), _cancellationToken);

    Assert.Null(content);
    _publishedContentQuerier.Verify(x => x.ReadAsync(Guid.Empty, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should query a key whose language is omitted.")]
  public async Task Given_KeyWithoutLanguage_When_HandleAsync_Then_KeyQueried()
  {
    PublishedContentKey key = new("page", "about", Language: null);

    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(Id: null, key), _cancellationToken);

    Assert.Same(_about, content);
    _publishedContentQuerier.Verify(x => x.ReadAsync(key, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should query a key whose unique name is empty.")]
  public async Task Given_EmptyUniqueName_When_HandleAsync_Then_KeyQueried()
  {
    PublishedContentKey key = new("page", string.Empty, "en");

    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(Id: null, key), _cancellationToken);

    Assert.Null(content);
    _publishedContentQuerier.Verify(x => x.ReadAsync(key, _cancellationToken), Times.Once);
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

    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(id, Key: null), _cancellationToken);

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

    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(id, Key: null), _cancellationToken);

    Assert.Same(expected, content);
    Assert.Null(content!.Invariant);
    Assert.Equal("accueil", Assert.Single(content.Locales).UniqueName);
  }

  [Fact(DisplayName = "It should return the published content when the identifier and the key select it.")]
  public async Task Given_SameContent_When_HandleAsync_Then_PublishedContentReturned()
  {
    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(_about.Id, _aboutKey), _cancellationToken);

    Assert.Same(_about, content);
    _publishedContentQuerier.Verify(x => x.ReadAsync(_about.Id, _cancellationToken), Times.Once);
    _publishedContentQuerier.Verify(x => x.ReadAsync(_aboutKey, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should return the published content found by identifier when the key does not match.")]
  public async Task Given_KeyMiss_When_HandleAsync_Then_IdMatchReturned()
  {
    PublishedContentKey missing = new("page", "missing", Language: null);

    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(_about.Id, missing), _cancellationToken);

    Assert.Same(_about, content);
    _publishedContentQuerier.Verify(x => x.ReadAsync(_about.Id, _cancellationToken), Times.Once);
    _publishedContentQuerier.Verify(x => x.ReadAsync(missing, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should return the published content found by key when the identifier does not match.")]
  public async Task Given_IdMiss_When_HandleAsync_Then_KeyMatchReturned()
  {
    Guid missing = _faker.Random.Guid();

    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(missing, _aboutKey), _cancellationToken);

    Assert.Same(_about, content);
    _publishedContentQuerier.Verify(x => x.ReadAsync(missing, _cancellationToken), Times.Once);
    _publishedContentQuerier.Verify(x => x.ReadAsync(_aboutKey, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw TooManyResultsException when multiple published contents were found.")]
  public async Task Given_MultipleFound_When_HandleAsync_Then_TooManyResultsException()
  {
    TooManyResultsException<PublishedContentDto> exception = await Assert.ThrowsAsync<TooManyResultsException<PublishedContentDto>>(
      () => _handler.HandleAsync(new ReadPublishedContentQuery(_about.Id, _homeKey), _cancellationToken));

    Assert.Equal(1, exception.Data["ExpectedCount"]);
    Assert.Equal(2, exception.Data["ActualCount"]);
    Assert.Equal(typeof(PublishedContentDto).GetNamespaceQualifiedName(), exception.Data["TypeName"]);
  }

  [Fact(DisplayName = "It should forward the cancellation token to the querier.")]
  public async Task Given_CancellationToken_When_HandleAsync_Then_TokenForwarded()
  {
    using CancellationTokenSource cts = new();
    _publishedContentQuerier.Setup(x => x.ReadAsync(_about.Id, cts.Token)).ReturnsAsync(_about);
    _publishedContentQuerier.Setup(x => x.ReadAsync(_aboutKey, cts.Token)).ReturnsAsync(_about);

    PublishedContentDto? content = await _handler.HandleAsync(new ReadPublishedContentQuery(_about.Id, _aboutKey), cts.Token);

    Assert.Same(_about, content);
    _publishedContentQuerier.Verify(x => x.ReadAsync(_about.Id, cts.Token), Times.Once);
    _publishedContentQuerier.Verify(x => x.ReadAsync(_aboutKey, cts.Token), Times.Once);
    _publishedContentQuerier.Verify(x => x.ReadAsync(_about.Id, default), Times.Never);
    _publishedContentQuerier.Verify(x => x.ReadAsync(_aboutKey, default), Times.Never);
  }

  [Fact(DisplayName = "It should propagate the identifier querier exception.")]
  public async Task Given_IdQuerierFailure_When_HandleAsync_Then_ExceptionPropagated()
  {
    Guid id = _faker.Random.Guid();
    InvalidOperationException expected = new("querier failed");
    _publishedContentQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ThrowsAsync(expected);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new ReadPublishedContentQuery(id, Key: null), _cancellationToken));

    Assert.Same(expected, exception);
  }

  [Fact(DisplayName = "It should propagate the key querier exception.")]
  public async Task Given_KeyQuerierFailure_When_HandleAsync_Then_ExceptionPropagated()
  {
    PublishedContentKey key = new("page", "about", Language: null);
    InvalidOperationException expected = new("key querier failed");
    _publishedContentQuerier.Setup(x => x.ReadAsync(key, _cancellationToken)).ThrowsAsync(expected);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new ReadPublishedContentQuery(Id: null, key), _cancellationToken));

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
      () => _handler.HandleAsync(new ReadPublishedContentQuery(id, Key: null), cts.Token));

    Assert.Equal(cts.Token, exception.CancellationToken);
    _publishedContentQuerier.Verify(x => x.ReadAsync(id, cts.Token), Times.Once);
  }

  private PublishedContentDto CreatePublishedContent(Guid id, string uniqueName)
  {
    return new PublishedContentDto
    {
      Id = id,
      Invariant = new PublishedContentLocaleDto
      {
        UniqueName = uniqueName,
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
          UniqueName = uniqueName,
          DisplayName = _faker.Commerce.ProductName(),
          Version = 2,
          PublishedBy = new ActorDto { DisplayName = "editor" },
          PublishedOn = DateTime.UtcNow
        }
      ]
    };
  }
}
