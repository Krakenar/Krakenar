using Bogus;
using Krakenar.Builders;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Localization;
using Moq;

namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class ContentManagerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Faker _faker = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentQuerier> _contentQuerier = new();
  private readonly Mock<IContentRepository> _contentRepository = new();
  private readonly Mock<IContentTypeQuerier> _contentTypeQuerier = new();
  private readonly Mock<IContentTypeRepository> _contentTypeRepository = new();
  private readonly Mock<IFieldTypeRepository> _fieldTypeRepository = new();
  private readonly Mock<IFieldValueValidatorFactory> _fieldValueValidatorFactory = new();
  private readonly ContentManager _manager;

  public ContentManagerTests()
  {
    _cancellationToken = default;
    _manager = new ContentManager(
      _applicationContext.Object,
      _contentQuerier.Object,
      _contentRepository.Object,
      _contentTypeQuerier.Object,
      _contentTypeRepository.Object,
      _fieldTypeRepository.Object,
      _fieldValueValidatorFactory.Object);

    _contentTypeRepository
      .Setup(x => x.LoadAsync(It.IsAny<ContentTypeId>(), _cancellationToken))
      .ReturnsAsync((ContentTypeId id, CancellationToken _) => new ContentTypeBuilder().WithId(id.EntityId).Build());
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
  public async Task Given_NoContentTypeConflict_When_SaveAsync_Then_Succeeds()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    _contentTypeQuerier.Setup(x => x.FindIdAsync("Page", _cancellationToken)).ReturnsAsync((ContentTypeId?)null);

    await _manager.SaveAsync(contentType, _cancellationToken);

    _contentTypeQuerier.Verify(x => x.FindIdAsync("Page", _cancellationToken), Times.Once);
    _contentTypeRepository.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should succeed when the found ID matches the same content type.")]
  public async Task Given_SameContentTypeId_When_SaveAsync_Then_Succeeds()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    _contentTypeQuerier.Setup(x => x.FindIdAsync("Page", _cancellationToken)).ReturnsAsync(contentType.Id);

    await _manager.SaveAsync(contentType, _cancellationToken);

    _contentTypeRepository.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should throw UniqueNameAlreadyUsedException when another content type uses the unique name.")]
  public async Task Given_ContentTypeConflict_When_SaveAsync_Then_UniqueNameAlreadyUsedException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    ContentTypeId conflictId = ContentTypeId.NewId(realmId: null);
    _contentTypeQuerier.Setup(x => x.FindIdAsync("Page", _cancellationToken)).ReturnsAsync(conflictId);

    await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(() => _manager.SaveAsync(contentType, _cancellationToken));

    _contentTypeRepository.Verify(x => x.SaveAsync(It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "SaveAsync: it should check content type uniqueness when the unique name changed.")]
  public async Task Given_ContentTypeUniqueNameChanged_When_SaveAsync_Then_QuerierCalled()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    contentType.ClearChanges();
    contentType.SetUniqueName(TestValues.UniqueName("Article"));
    _contentTypeQuerier.Setup(x => x.FindIdAsync("Article", _cancellationToken)).ReturnsAsync((ContentTypeId?)null);

    await _manager.SaveAsync(contentType, _cancellationToken);

    _contentTypeQuerier.Verify(x => x.FindIdAsync("Article", _cancellationToken), Times.Once);
    _contentTypeRepository.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should skip content type uniqueness check when the unique name did not change.")]
  public async Task Given_NoContentTypeUniqueNameChange_When_SaveAsync_Then_QuerierNotCalled()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    contentType.ClearChanges();
    contentType.Update(isInvariant: true, displayName: null, description: null);

    await _manager.SaveAsync(contentType, _cancellationToken);

    _contentTypeQuerier.Verify(x => x.FindIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _contentTypeRepository.Verify(x => x.SaveAsync(contentType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should succeed when no conflicting content exists.")]
  public async Task Given_NoConflict_When_SaveAsync_Then_Succeeds()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    _contentQuerier.Setup(x => x.FindIdAsync(content.ContentTypeId, null, content.Invariant.UniqueName, _cancellationToken))
      .ReturnsAsync((ContentId?)null);

    await _manager.SaveAsync(content, cancellationToken: _cancellationToken);

    _contentQuerier.Verify(x => x.FindIdAsync(content.ContentTypeId, null, content.Invariant.UniqueName, _cancellationToken), Times.Once);
    _contentRepository.Verify(x => x.SaveAsync(content, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should succeed when the found ID matches the same content.")]
  public async Task Given_SameId_When_SaveAsync_Then_Succeeds()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    _contentQuerier.Setup(x => x.FindIdAsync(content.ContentTypeId, null, content.Invariant.UniqueName, _cancellationToken))
      .ReturnsAsync(content.Id);

    await _manager.SaveAsync(content, cancellationToken: _cancellationToken);

    _contentRepository.Verify(x => x.SaveAsync(content, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should throw ContentUniqueNameAlreadyUsedException when another content uses the unique name.")]
  public async Task Given_Conflict_When_SaveAsync_Then_ContentUniqueNameAlreadyUsedException()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    ContentId conflictId = ContentId.NewId(null);
    _contentQuerier.Setup(x => x.FindIdAsync(content.ContentTypeId, null, content.Invariant.UniqueName, _cancellationToken))
      .ReturnsAsync(conflictId);

    var exception = await Assert.ThrowsAsync<ContentUniqueNameAlreadyUsedException>(
      () => _manager.SaveAsync(content, cancellationToken: _cancellationToken));

    Assert.Equal(content.EntityId, exception.Data["ContentId"]);
    Assert.Equal(ContentStatus.Latest, exception.Data["ContentStatus"]);
    Assert.Equal(conflictId.EntityId, exception.Data["ConflictId"]);
    Assert.Equal("Home", exception.Data["AttemptedValue"]);
    Assert.Null(exception.Data["LanguageId"]);
    _contentRepository.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "SaveAsync: it should check uniqueness when the invariant unique name changed.")]
  public async Task Given_InvariantChanged_When_SaveAsync_Then_QuerierCalledForInvariant()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.ClearChanges();
    ContentLocale locale = new(TestValues.UniqueName("About"));
    content.SetInvariant(locale);
    _contentQuerier.Setup(x => x.FindIdAsync(content.ContentTypeId, null, locale.UniqueName, _cancellationToken))
      .ReturnsAsync((ContentId?)null);

    await _manager.SaveAsync(content, cancellationToken: _cancellationToken);

    _contentQuerier.Verify(x => x.FindIdAsync(content.ContentTypeId, null, locale.UniqueName, _cancellationToken), Times.Once);
    _contentRepository.Verify(x => x.SaveAsync(content, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should check uniqueness for a changed language locale.")]
  public async Task Given_LocaleChanged_When_SaveAsync_Then_QuerierCalledForLanguage()
  {
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithUniqueName("Home").Build();
    content.ClearChanges();
    ContentLocale locale = new(TestValues.UniqueName("About"));
    content.SetLocale(language, locale);
    _contentQuerier.Setup(x => x.FindIdAsync(content.ContentTypeId, language.Id, locale.UniqueName, _cancellationToken))
      .ReturnsAsync((ContentId?)null);

    await _manager.SaveAsync(content, cancellationToken: _cancellationToken);

    _contentQuerier.Verify(x => x.FindIdAsync(content.ContentTypeId, language.Id, locale.UniqueName, _cancellationToken), Times.Once);
    _contentQuerier.Verify(x => x.FindIdAsync(content.ContentTypeId, null, It.IsAny<UniqueName>(), It.IsAny<CancellationToken>()), Times.Never);
    _contentRepository.Verify(x => x.SaveAsync(content, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should check uniqueness for both invariant and locale on create with language.")]
  public async Task Given_CreatedWithLanguage_When_SaveAsync_Then_BothChecked()
  {
    Language language = new(LanguageId.NewId(null), new Locale("fr"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder()
      .WithContentType(contentType)
      .WithLanguage(language)
      .WithUniqueName("Home")
      .Build();
    _contentQuerier.Setup(x => x.FindIdAsync(content.ContentTypeId, null, content.Invariant.UniqueName, _cancellationToken))
      .ReturnsAsync((ContentId?)null);
    _contentQuerier.Setup(x => x.FindIdAsync(content.ContentTypeId, language.Id, content.FindLocale(language.Id).UniqueName, _cancellationToken))
      .ReturnsAsync((ContentId?)null);

    await _manager.SaveAsync(content, cancellationToken: _cancellationToken);

    _contentQuerier.Verify(x => x.FindIdAsync(content.ContentTypeId, null, content.Invariant.UniqueName, _cancellationToken), Times.Once);
    _contentQuerier.Verify(x => x.FindIdAsync(content.ContentTypeId, language.Id, content.FindLocale(language.Id).UniqueName, _cancellationToken), Times.Once);
    _contentRepository.Verify(x => x.SaveAsync(content, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should skip uniqueness check when neither invariant nor locale changed.")]
  public async Task Given_NoLocaleChanges_When_SaveAsync_Then_NotQueried()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.ClearChanges();

    await _manager.SaveAsync(content, cancellationToken: _cancellationToken);

    _contentQuerier.Verify(x => x.FindIdAsync(It.IsAny<ContentTypeId>(), It.IsAny<LanguageId?>(), It.IsAny<UniqueName>(), It.IsAny<CancellationToken>()), Times.Never);
    _contentRepository.Verify(x => x.SaveAsync(content, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should throw when a language locale unique name conflicts.")]
  public async Task Given_LanguageConflict_When_SaveAsync_Then_ContentUniqueNameAlreadyUsedException()
  {
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithUniqueName("Home").Build();
    content.ClearChanges();
    ContentLocale locale = new(TestValues.UniqueName("About"));
    content.SetLocale(language, locale);
    ContentId conflictId = ContentId.NewId(null);
    _contentQuerier.Setup(x => x.FindIdAsync(content.ContentTypeId, language.Id, locale.UniqueName, _cancellationToken))
      .ReturnsAsync(conflictId);

    var exception = await Assert.ThrowsAsync<ContentUniqueNameAlreadyUsedException>(
      () => _manager.SaveAsync(content, cancellationToken: _cancellationToken));

    Assert.Equal(language.EntityId, exception.Data["LanguageId"]);
    Assert.Equal(ContentStatus.Latest, exception.Data["ContentStatus"]);
    Assert.Equal(conflictId.EntityId, exception.Data["ConflictId"]);
    Assert.Equal("About", exception.Data["AttemptedValue"]);
    _contentRepository.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "SaveAsync: it should skip published uniqueness check when the locale is not being published.")]
  public async Task Given_DraftSave_When_SaveAsync_Then_FindPublishedIdNotCalled()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    _contentQuerier.Setup(x => x.FindIdAsync(content.ContentTypeId, null, content.Invariant.UniqueName, _cancellationToken))
      .ReturnsAsync((ContentId?)null);

    await _manager.SaveAsync(content, cancellationToken: _cancellationToken);

    _contentQuerier.Verify(
      x => x.FindPublishedIdAsync(It.IsAny<ContentTypeId>(), It.IsAny<LanguageId?>(), It.IsAny<UniqueName>(), It.IsAny<CancellationToken>()),
      Times.Never);
  }

  [Fact(DisplayName = "SaveAsync: it should skip published uniqueness check when a published locale is edited.")]
  public async Task Given_PublishedLocaleEdited_When_SaveAsync_Then_FindPublishedIdNotCalled()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.PublishInvariant();
    content.ClearChanges();
    ContentLocale locale = new(TestValues.UniqueName("About"));
    content.SetInvariant(locale);
    _contentQuerier.Setup(x => x.FindIdAsync(content.ContentTypeId, null, locale.UniqueName, _cancellationToken))
      .ReturnsAsync((ContentId?)null);

    await _manager.SaveAsync(content, cancellationToken: _cancellationToken);

    _contentQuerier.Verify(x => x.FindIdAsync(content.ContentTypeId, null, locale.UniqueName, _cancellationToken), Times.Once);
    _contentQuerier.Verify(
      x => x.FindPublishedIdAsync(It.IsAny<ContentTypeId>(), It.IsAny<LanguageId?>(), It.IsAny<UniqueName>(), It.IsAny<CancellationToken>()),
      Times.Never);
    _contentRepository.Verify(x => x.SaveAsync(content, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should succeed when publishing and the published unique name belongs to the same content.")]
  public async Task Given_SamePublishedId_When_PublishSaveAsync_Then_Succeeds()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.ClearChanges();
    content.PublishInvariant();
    _contentQuerier.Setup(x => x.FindIdAsync(content.ContentTypeId, null, content.Invariant.UniqueName, _cancellationToken))
      .ReturnsAsync(content.Id);
    _contentQuerier.Setup(x => x.FindPublishedIdAsync(content.ContentTypeId, null, content.Invariant.UniqueName, _cancellationToken))
      .ReturnsAsync(content.Id);

    await _manager.SaveAsync(content, cancellationToken: _cancellationToken);

    _contentQuerier.Verify(x => x.FindPublishedIdAsync(content.ContentTypeId, null, content.Invariant.UniqueName, _cancellationToken), Times.Once);
    _contentRepository.Verify(x => x.SaveAsync(content, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should throw ContentUniqueNameAlreadyUsedException when publishing a unique name used by another published content.")]
  public async Task Given_PublishedConflict_When_PublishSaveAsync_Then_ContentUniqueNameAlreadyUsedException()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.ClearChanges();
    content.PublishInvariant();
    ContentId conflictId = ContentId.NewId(null);
    _contentQuerier.Setup(x => x.FindIdAsync(content.ContentTypeId, null, content.Invariant.UniqueName, _cancellationToken))
      .ReturnsAsync(content.Id);
    _contentQuerier.Setup(x => x.FindPublishedIdAsync(content.ContentTypeId, null, content.Invariant.UniqueName, _cancellationToken))
      .ReturnsAsync(conflictId);

    ContentUniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<ContentUniqueNameAlreadyUsedException>(
      () => _manager.SaveAsync(content, cancellationToken: _cancellationToken));

    Assert.Equal(content.EntityId, exception.Data["ContentId"]);
    Assert.Equal(ContentStatus.Published, exception.Data["ContentStatus"]);
    Assert.Equal(conflictId.EntityId, exception.Data["ConflictId"]);
    Assert.Equal("Home", exception.Data["AttemptedValue"]);
    Assert.Null(exception.Data["LanguageId"]);
    _contentRepository.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "SaveAsync: it should throw ContentUniqueNameAlreadyUsedException when publishing a language locale whose published unique name is used.")]
  public async Task Given_PublishedLanguageConflict_When_PublishSaveAsync_Then_ContentUniqueNameAlreadyUsedException()
  {
    Language language = new(LanguageId.NewId(null), new Locale("en"));
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    Content content = new ContentBuilder().WithContentType(contentType).WithLanguage(language).WithUniqueName("Home").Build();
    content.ClearChanges();
    content.PublishLocale(language);
    ContentId conflictId = ContentId.NewId(null);
    UniqueName uniqueName = content.FindLocale(language.Id).UniqueName;
    _contentQuerier.Setup(x => x.FindIdAsync(content.ContentTypeId, language.Id, uniqueName, _cancellationToken))
      .ReturnsAsync(content.Id);
    _contentQuerier.Setup(x => x.FindPublishedIdAsync(content.ContentTypeId, language.Id, uniqueName, _cancellationToken))
      .ReturnsAsync(conflictId);

    ContentUniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<ContentUniqueNameAlreadyUsedException>(
      () => _manager.SaveAsync(content, cancellationToken: _cancellationToken));

    Assert.Equal(language.EntityId, exception.Data["LanguageId"]);
    Assert.Equal(ContentStatus.Published, exception.Data["ContentStatus"]);
    Assert.Equal(conflictId.EntityId, exception.Data["ConflictId"]);
    _contentQuerier.Verify(x => x.FindPublishedIdAsync(content.ContentTypeId, null, It.IsAny<UniqueName>(), It.IsAny<CancellationToken>()), Times.Never);
    _contentRepository.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "SaveAsync: it should prefer the latest unique name conflict over the published conflict.")]
  public async Task Given_LatestAndPublishedConflicts_When_PublishSaveAsync_Then_LatestConflictThrown()
  {
    Content content = new ContentBuilder().WithUniqueName("Home").Build();
    content.ClearChanges();
    content.PublishInvariant();
    ContentId latestConflictId = ContentId.NewId(null);
    ContentId publishedConflictId = ContentId.NewId(null);
    _contentQuerier.Setup(x => x.FindIdAsync(content.ContentTypeId, null, content.Invariant.UniqueName, _cancellationToken))
      .ReturnsAsync(latestConflictId);
    _contentQuerier.Setup(x => x.FindPublishedIdAsync(content.ContentTypeId, null, content.Invariant.UniqueName, _cancellationToken))
      .ReturnsAsync(publishedConflictId);

    ContentUniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<ContentUniqueNameAlreadyUsedException>(
      () => _manager.SaveAsync(content, cancellationToken: _cancellationToken));

    Assert.Equal(ContentStatus.Latest, exception.Data["ContentStatus"]);
    Assert.Equal(latestConflictId.EntityId, exception.Data["ConflictId"]);
    _contentQuerier.Verify(
      x => x.FindPublishedIdAsync(It.IsAny<ContentTypeId>(), It.IsAny<LanguageId?>(), It.IsAny<UniqueName>(), It.IsAny<CancellationToken>()),
      Times.Never);
  }
}
