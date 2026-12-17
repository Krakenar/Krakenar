using Bogus;
using Krakenar.Builders;
using Moq;

namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class ContentTypeManagerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentTypeQuerier> _contentTypeQuerier = new();
  private readonly Mock<IContentTypeRepository> _contentTypeRepository = new();

  private readonly ContentTypeManager _manager;

  public ContentTypeManagerTests()
  {
    _manager = new ContentTypeManager(_applicationContext.Object, _contentTypeQuerier.Object, _contentTypeRepository.Object);
  }

  [Fact(DisplayName = "FindAsync: it should load the content type by ContentTypeId when the input is a Guid.")]
  public async Task Given_GuidFound_When_FindAsync_Then_Returned()
  {
    Guid id = _faker.Random.Guid();
    ContentTypeId contentTypeId = new(realmId: null, id);
    ContentType contentType = new ContentTypeBuilder().WithId(id).WithUniqueName("Page").Build();
    _contentTypeRepository.Setup(x => x.LoadAsync(contentTypeId, _cancellationToken)).ReturnsAsync(contentType);

    ContentType result = await _manager.FindAsync(id.ToString(), "ContentType", _cancellationToken);

    Assert.Same(contentType, result);
    _contentTypeRepository.Verify(x => x.LoadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "FindAsync: it should fall back to unique name when not found by Guid.")]
  public async Task Given_GuidNotFound_When_FindAsync_Then_FallbackToUniqueName()
  {
    string value = _faker.Random.Guid().ToString();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    _contentTypeRepository.Setup(x => x.LoadAsync(It.IsAny<ContentTypeId>(), _cancellationToken)).ReturnsAsync((ContentType?)null);
    _contentTypeRepository.Setup(x => x.LoadAsync(value, _cancellationToken)).ReturnsAsync(contentType);

    ContentType result = await _manager.FindAsync(value, "ContentType", _cancellationToken);

    Assert.Same(contentType, result);
  }

  [Fact(DisplayName = "FindAsync: it should load by unique name.")]
  public async Task Given_UniqueName_When_FindAsync_Then_Returned()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    _contentTypeRepository.Setup(x => x.LoadAsync("Page", _cancellationToken)).ReturnsAsync(contentType);

    ContentType result = await _manager.FindAsync("Page", "ContentType", _cancellationToken);

    Assert.Same(contentType, result);
  }

  [Fact(DisplayName = "FindAsync: it should throw EntityNotFoundException when the content type is not found.")]
  public async Task Given_NotFound_When_FindAsync_Then_EntityNotFoundException()
  {
    _contentTypeRepository.Setup(x => x.LoadAsync("missing", _cancellationToken)).ReturnsAsync((ContentType?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _manager.FindAsync("missing", "ContentType", _cancellationToken));
  }

  [Fact(DisplayName = "SaveAsync: it should succeed when no conflicting content type exists.")]
  public async Task Given_NoConflict_When_SaveAsync_Then_Succeeds()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    _contentTypeQuerier.Setup(x => x.FindIdAsync("Page", _cancellationToken)).ReturnsAsync((ContentTypeId?)null);

    await _manager.SaveAsync(contentType, _cancellationToken);

    _contentTypeQuerier.Verify(x => x.FindIdAsync("Page", _cancellationToken), Times.Once);
    _contentTypeRepository.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should succeed when the found ID matches the same content type.")]
  public async Task Given_SameId_When_SaveAsync_Then_Succeeds()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    _contentTypeQuerier.Setup(x => x.FindIdAsync("Page", _cancellationToken)).ReturnsAsync(contentType.Id);

    await _manager.SaveAsync(contentType, _cancellationToken);

    _contentTypeRepository.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should throw UniqueNameAlreadyUsedException when another content type uses the unique name.")]
  public async Task Given_Conflict_When_SaveAsync_Then_UniqueNameAlreadyUsedException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    ContentTypeId conflictId = ContentTypeId.NewId(realmId: null);
    _contentTypeQuerier.Setup(x => x.FindIdAsync("Page", _cancellationToken)).ReturnsAsync(conflictId);

    await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(() => _manager.SaveAsync(contentType, _cancellationToken));

    _contentTypeRepository.Verify(x => x.SaveAsync(It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "SaveAsync: it should check uniqueness when the unique name changed.")]
  public async Task Given_UniqueNameChanged_When_SaveAsync_Then_QuerierCalled()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    contentType.ClearChanges();
    contentType.SetUniqueName(TestValues.UniqueName("Article"));
    _contentTypeQuerier.Setup(x => x.FindIdAsync("Article", _cancellationToken)).ReturnsAsync((ContentTypeId?)null);

    await _manager.SaveAsync(contentType, _cancellationToken);

    _contentTypeQuerier.Verify(x => x.FindIdAsync("Article", _cancellationToken), Times.Once);
    _contentTypeRepository.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should skip uniqueness check when the unique name did not change.")]
  public async Task Given_NoUniqueNameChange_When_SaveAsync_Then_QuerierNotCalled()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    contentType.ClearChanges();
    contentType.Update(isInvariant: true, displayName: null, description: null);

    await _manager.SaveAsync(contentType, _cancellationToken);

    _contentTypeQuerier.Verify(x => x.FindIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _contentTypeRepository.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
  }
}
