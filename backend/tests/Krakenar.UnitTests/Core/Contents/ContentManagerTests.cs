using Krakenar.Builders;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Localization;
using Moq;

namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class ContentManagerTests
{
  private readonly CancellationToken _cancellationToken = default;

  private readonly Mock<IContentQuerier> _contentQuerier = new();
  private readonly Mock<IContentRepository> _contentRepository = new();
  private readonly Mock<IContentTypeRepository> _contentTypeRepository = new();
  private readonly Mock<IFieldTypeRepository> _fieldTypeRepository = new();
  private readonly Mock<IFieldValueValidatorFactory> _fieldValueValidatorFactory = new();
  private readonly ContentManager _manager;

  public ContentManagerTests()
  {
    _manager = new ContentManager(
      _contentQuerier.Object,
      _contentRepository.Object,
      _contentTypeRepository.Object,
      _fieldTypeRepository.Object,
      _fieldValueValidatorFactory.Object);

    _contentTypeRepository
      .Setup(x => x.LoadAsync(It.IsAny<ContentTypeId>(), _cancellationToken))
      .ReturnsAsync((ContentTypeId id, CancellationToken _) => new ContentTypeBuilder().WithId(id.EntityId).Build());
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
    Assert.Equal(conflictId.EntityId, exception.Data["ConflictId"]);
    Assert.Equal("Home", exception.Data["UniqueName"]);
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
    Assert.Equal(conflictId.EntityId, exception.Data["ConflictId"]);
    Assert.Equal("About", exception.Data["UniqueName"]);
    _contentRepository.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
