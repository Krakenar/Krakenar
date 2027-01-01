using Bogus;
using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Logitar;
using Moq;

namespace Krakenar.Core.Contents.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class ReadContentTypeQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IContentTypeQuerier> _contentTypeQuerier = new();
  private readonly ReadContentTypeQueryHandler _handler;

  private readonly ContentTypeDto _page;
  private readonly ContentTypeDto _settings;

  public ReadContentTypeQueryHandlerTests()
  {
    _cancellationToken = default;
    _handler = new ReadContentTypeQueryHandler(_contentTypeQuerier.Object);
    _contentTypeQuerier.Setup(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((ContentTypeDto?)null);
    _contentTypeQuerier.Setup(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((ContentTypeDto?)null);
    _page = ContentType("Page", isInvariant: false);
    _settings = ContentType("Settings", isInvariant: true);
    _contentTypeQuerier.Setup(x => x.ReadAsync(_page.Id, _cancellationToken)).ReturnsAsync(_page);
    _contentTypeQuerier.Setup(x => x.ReadAsync(_settings.Id, _cancellationToken)).ReturnsAsync(_settings);
    _contentTypeQuerier.Setup(x => x.ReadAsync(_page.UniqueName, _cancellationToken)).ReturnsAsync(_page);
    _contentTypeQuerier.Setup(x => x.ReadAsync(_settings.UniqueName, _cancellationToken)).ReturnsAsync(_settings);
  }

  [Fact(DisplayName = "It should return null when no content type was found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_NullReturned()
  {
    ReadContentTypeQuery query = new(_faker.Random.Guid(), _faker.Internet.UserName());

    Assert.Null(await _handler.HandleAsync(query, _cancellationToken));
  }

  [Fact(DisplayName = "It should return the content type found by identifier.")]
  public async Task Given_FoundById_When_HandleAsync_Then_ContentTypeReturned()
  {
    ReadContentTypeQuery query = new(_page.Id, null);

    ContentTypeDto? contentType = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_page, contentType);
    _contentTypeQuerier.Verify(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should return the content type found by unique name.")]
  public async Task Given_FoundByUniqueName_When_HandleAsync_Then_ContentTypeReturned()
  {
    ReadContentTypeQuery query = new(Id: null, _settings.UniqueName);

    ContentTypeDto? contentType = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_settings, contentType);
    Assert.NotNull(contentType);
    Assert.True(contentType.IsInvariant);
    _contentTypeQuerier.Verify(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should ignore a blank unique name.")]
  public async Task Given_BlankUniqueName_When_HandleAsync_Then_IdUsed()
  {
    ReadContentTypeQuery query = new(_page.Id, "   ");

    ContentTypeDto? contentType = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_page, contentType);
    _contentTypeQuerier.Verify(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should return the content type when the identifier and the unique name select it.")]
  public async Task Given_SameContentType_When_HandleAsync_Then_ContentTypeReturned()
  {
    ReadContentTypeQuery query = new(_page.Id, _page.UniqueName);

    ContentTypeDto? contentType = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_page, contentType);
    _contentTypeQuerier.Verify(x => x.ReadAsync(_page.Id, _cancellationToken), Times.Once);
    _contentTypeQuerier.Verify(x => x.ReadAsync(_page.UniqueName, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "It should throw TooManyResultsException when multiple content types were found.")]
  public async Task Given_MultipleFound_When_HandleAsync_Then_TooManyResultsException()
  {
    ReadContentTypeQuery query = new(_page.Id, _settings.UniqueName);

    var exception = await Assert.ThrowsAsync<TooManyResultsException<ContentTypeDto>>(
      () => _handler.HandleAsync(query, _cancellationToken));

    Assert.Equal(1, exception.Data["ExpectedCount"]);
    Assert.Equal(2, exception.Data["ActualCount"]);
    Assert.Equal(typeof(ContentTypeDto).GetNamespaceQualifiedName(), exception.Data["TypeName"]);
  }

  [Theory(DisplayName = "It should return null without querying when no criterion is usable.")]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("   ")]
  [InlineData("\t")]
  public async Task Given_NoCriterion_When_HandleAsync_Then_NullWithoutQuery(string? uniqueName)
  {
    Assert.Null(await _handler.HandleAsync(new ReadContentTypeQuery(null, uniqueName), _cancellationToken));

    _contentTypeQuerier.Verify(x => x.ReadAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    _contentTypeQuerier.Verify(x => x.ReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should return the content type found by identifier when the unique name does not match.")]
  public async Task Given_UniqueNameMiss_When_HandleAsync_Then_IdMatchReturned()
  {
    ReadContentTypeQuery query = new(_page.Id, _faker.Internet.UserName());

    ContentTypeDto? contentType = await _handler.HandleAsync(query, _cancellationToken);

    Assert.Same(_page, contentType);
    _contentTypeQuerier.Verify(x => x.ReadAsync(query.Id!.Value, _cancellationToken), Times.Once);
    _contentTypeQuerier.Verify(x => x.ReadAsync(query.UniqueName!, _cancellationToken), Times.Once);
  }

  private ContentTypeDto ContentType(string uniqueName, bool isInvariant) => new()
  {
    Id = _faker.Random.Guid(),
    UniqueName = uniqueName,
    IsInvariant = isInvariant,
    DisplayName = _faker.Commerce.Department()
  };
}
