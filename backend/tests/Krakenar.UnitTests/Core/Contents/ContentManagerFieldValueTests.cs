using FluentValidation;
using FluentValidation.Results;
using Krakenar.Builders;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Localization;
using Moq;

namespace Krakenar.Core.Contents;

[Trait(Traits.Category, Categories.Unit)]
public class ContentManagerFieldValueTests
{
  private readonly CancellationToken _cancellationToken;

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentQuerier> _contentQuerier = new();
  private readonly Mock<IContentRepository> _contentRepository = new();
  private readonly Mock<IContentTypeQuerier> _contentTypeQuerier = new();
  private readonly Mock<IContentTypeRepository> _contentTypeRepository = new();
  private readonly Mock<IFieldTypeRepository> _fieldTypeRepository = new();
  private readonly ContentManager _manager;

  public ContentManagerFieldValueTests()
  {
    _cancellationToken = default;
    _manager = new ContentManager(
      _applicationContext.Object,
      _contentQuerier.Object,
      _contentRepository.Object,
      _contentTypeQuerier.Object,
      _contentTypeRepository.Object,
      _fieldTypeRepository.Object,
      new FieldValueValidatorFactory(_contentQuerier.Object));

    _contentQuerier.Setup(x => x.FindIdAsync(It.IsAny<ContentTypeId>(), It.IsAny<LanguageId?>(), It.IsAny<UniqueName>(), _cancellationToken))
      .ReturnsAsync((ContentId?)null);
    _contentQuerier.Setup(x => x.FindPublishedIdAsync(It.IsAny<ContentTypeId>(), It.IsAny<LanguageId?>(), It.IsAny<UniqueName>(), _cancellationToken))
      .ReturnsAsync((ContentId?)null);
    _contentQuerier.Setup(x => x.FindConflictsAsync(
        It.IsAny<ContentTypeId>(),
        It.IsAny<ContentId>(),
        It.IsAny<LanguageId?>(),
        It.IsAny<ContentStatus>(),
        It.IsAny<IReadOnlyDictionary<Guid, FieldValue>>(),
        _cancellationToken))
      .ReturnsAsync(Array.Empty<FieldValueConflict>());
  }

  [Fact(DisplayName = "SaveAsync: it should validate field values and save when they are valid.")]
  public async Task Given_ValidFieldValues_When_SaveAsync_Then_Saved()
  {
    (ContentType contentType, FieldType fieldType, FieldDefinition field, Content content) = CreateContentWithField(
      new StringSettings(minimumLength: 1, maximumLength: 20),
      "Hello");

    await _manager.SaveAsync(content, contentType, _cancellationToken);

    _fieldTypeRepository.Verify(x => x.LoadAsync(It.Is<IEnumerable<FieldTypeId>>(ids => ids.Contains(fieldType.Id)), _cancellationToken), Times.Once);
    _contentRepository.Verify(x => x.SaveAsync(content, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should throw ValidationException when a field value is invalid.")]
  public async Task Given_InvalidFieldValue_When_SaveAsync_Then_ValidationException()
  {
    (ContentType contentType, _, FieldDefinition field, Content content) = CreateContentWithField(
      new StringSettings(minimumLength: 5, maximumLength: 10),
      "ab");

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => _manager.SaveAsync(content, contentType, _cancellationToken));

    ValidationFailure failure = Assert.Single(exception.Errors);
    Assert.Equal("MinimumLengthValidator", failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    FieldSettingsState<Contracts.Fields.Settings.IStringSettings> state =
      Assert.IsType<FieldSettingsState<Contracts.Fields.Settings.IStringSettings>>(failure.CustomState);
    Assert.Equal(field.Id, state.Id);
    Assert.Equal(field.UniqueName.Value, state.Name);
    _contentRepository.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "SaveAsync: it should throw ValidationException when a field is undefined.")]
  public async Task Given_UndefinedField_When_SaveAsync_Then_ValidationException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    Guid unknownFieldId = Guid.NewGuid();
    ContentLocale locale = new(TestValues.UniqueName("Home"), fieldValues: new Dictionary<Guid, FieldValue>
    {
      [unknownFieldId] = new("value")
    }.AsReadOnly());
    Content content = new(ContentId.NewId(null), contentType, locale);

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => _manager.SaveAsync(content, contentType, _cancellationToken));

    ValidationFailure failure = Assert.Single(exception.Errors);
    Assert.Equal("FieldDefinitionValidator", failure.ErrorCode);
    Assert.Equal("value", failure.AttemptedValue);
    FieldDefinitionState state = Assert.IsType<FieldDefinitionState>(failure.CustomState);
    Assert.Equal(unknownFieldId, state.Id);
  }

  [Fact(DisplayName = "SaveAsync: it should throw ValidationException when an invariant field is saved on a locale.")]
  public async Task Given_InvariantFieldOnLocale_When_SaveAsync_Then_ValidationException()
  {
    FieldType fieldType = new(FieldTypeId.NewId(null), TestValues.UniqueName("Slug"), new StringSettings());
    FieldDefinition field = new FieldDefinitionBuilder()
      .WithFieldTypeId(fieldType.Id)
      .WithUniqueName("Slug")
      .WithIsInvariant()
      .Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    contentType.SetField(field);
    contentType.ClearChanges();

    Language language = new(LanguageId.NewId(null), new Locale("en"));
    Content content = new ContentBuilder().WithContentType(contentType).WithUniqueName("Home").Build();
    content.ClearChanges();
    content.SetLocale(language, new ContentLocale(TestValues.UniqueName("Home"), fieldValues: new Dictionary<Guid, FieldValue>
    {
      [field.Id] = new("home")
    }.AsReadOnly()));

    SetupFieldTypes(fieldType);

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => _manager.SaveAsync(content, contentType, _cancellationToken));

    ValidationFailure failure = Assert.Single(exception.Errors);
    Assert.Equal("InvariantFieldValidator", failure.ErrorCode);
    Assert.Equal("home", failure.AttemptedValue);
  }

  [Fact(DisplayName = "SaveAsync: it should allow a missing required field when saving a draft.")]
  public async Task Given_MissingRequiredFieldOnDraft_When_SaveAsync_Then_Saved()
  {
    FieldType fieldType = new(FieldTypeId.NewId(null), TestValues.UniqueName("Title"), new StringSettings());
    FieldDefinition field = new FieldDefinitionBuilder()
      .WithFieldTypeId(fieldType.Id)
      .WithUniqueName("Title")
      .WithIsInvariant()
      .WithIsRequired()
      .Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    contentType.SetField(field);
    contentType.ClearChanges();

    Content content = new(ContentId.NewId(null), contentType, new ContentLocale(TestValues.UniqueName("Home")));
    SetupFieldTypes(fieldType);

    await _manager.SaveAsync(content, contentType, _cancellationToken);

    _contentRepository.Verify(x => x.SaveAsync(content, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should throw ValidationException when a required field is missing on publish.")]
  public async Task Given_MissingRequiredFieldOnPublish_When_SaveAsync_Then_ValidationException()
  {
    FieldType fieldType = new(FieldTypeId.NewId(null), TestValues.UniqueName("Title"), new StringSettings());
    FieldDefinition field = new FieldDefinitionBuilder()
      .WithFieldTypeId(fieldType.Id)
      .WithUniqueName("Title")
      .WithIsInvariant()
      .WithIsRequired()
      .Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    contentType.SetField(field);
    contentType.ClearChanges();

    Content content = new(ContentId.NewId(null), contentType, new ContentLocale(TestValues.UniqueName("Home")));
    content.ClearChanges();
    content.PublishInvariant();
    SetupFieldTypes(fieldType);

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => _manager.SaveAsync(content, contentType, _cancellationToken));

    ValidationFailure failure = Assert.Single(exception.Errors);
    Assert.Equal("RequiredFieldValidator", failure.ErrorCode);
    Assert.Equal("FieldValues", failure.PropertyName);
    FieldDefinitionState state = Assert.IsType<FieldDefinitionState>(failure.CustomState);
    Assert.Equal(field.Id, state.Id);
    _contentRepository.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "SaveAsync: it should publish when required fields are present.")]
  public async Task Given_RequiredFieldPresent_When_PublishSaveAsync_Then_Saved()
  {
    FieldType fieldType = new(FieldTypeId.NewId(null), TestValues.UniqueName("Title"), new StringSettings());
    FieldDefinition field = new FieldDefinitionBuilder()
      .WithFieldTypeId(fieldType.Id)
      .WithUniqueName("Title")
      .WithIsInvariant()
      .WithIsRequired()
      .Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    contentType.SetField(field);
    contentType.ClearChanges();

    ContentLocale locale = new(TestValues.UniqueName("Home"), fieldValues: new Dictionary<Guid, FieldValue>
    {
      [field.Id] = new("Home")
    }.AsReadOnly());
    Content content = new(ContentId.NewId(null), contentType, locale);
    content.ClearChanges();
    content.PublishInvariant();
    SetupFieldTypes(fieldType);

    await _manager.SaveAsync(content, contentType, _cancellationToken);

    _contentRepository.Verify(x => x.SaveAsync(content, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should check unique conflicts against Published status when publishing.")]
  public async Task Given_UniqueConflictOnPublish_When_SaveAsync_Then_FieldValueConflictException()
  {
    FieldType fieldType = new(FieldTypeId.NewId(null), TestValues.UniqueName("Slug"), new StringSettings());
    FieldDefinition field = new FieldDefinitionBuilder()
      .WithFieldTypeId(fieldType.Id)
      .WithUniqueName("Slug")
      .WithIsInvariant()
      .WithIsUnique()
      .Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    contentType.SetField(field);
    contentType.ClearChanges();

    ContentLocale locale = new(TestValues.UniqueName("Home"), fieldValues: new Dictionary<Guid, FieldValue>
    {
      [field.Id] = new("home")
    }.AsReadOnly());
    Content content = new(ContentId.NewId(null), contentType, locale);
    content.ClearChanges();
    content.PublishInvariant();
    ContentId conflictId = ContentId.NewId(null);

    SetupFieldTypes(fieldType);
    _contentQuerier.Setup(x => x.FindConflictsAsync(
        contentType.Id,
        content.Id,
        null,
        ContentStatus.Published,
        It.IsAny<IReadOnlyDictionary<Guid, FieldValue>>(),
        _cancellationToken))
      .ReturnsAsync([new FieldValueConflict(field.Id, conflictId)]);

    FieldValueConflictException exception = await Assert.ThrowsAsync<FieldValueConflictException>(
      () => _manager.SaveAsync(content, contentType, _cancellationToken));

    Assert.Equal(content.EntityId, exception.Data["ContentId"]);
    FieldConflictFailure failure = Assert.Single((IEnumerable<FieldConflictFailure>)exception.Data["Errors"]!);
    Assert.Equal("UniqueFieldValidator", failure.ErrorCode);
    _contentRepository.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "SaveAsync: it should not require published fields when unpublishing.")]
  public async Task Given_Unpublish_When_SaveAsync_Then_RequiredFieldsNotChecked()
  {
    FieldType fieldType = new(FieldTypeId.NewId(null), TestValues.UniqueName("Title"), new StringSettings());
    FieldDefinition field = new FieldDefinitionBuilder()
      .WithFieldTypeId(fieldType.Id)
      .WithUniqueName("Title")
      .WithIsInvariant()
      .WithIsRequired()
      .Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    contentType.SetField(field);
    contentType.ClearChanges();

    Content content = new(ContentId.NewId(null), contentType, new ContentLocale(TestValues.UniqueName("Home")));
    content.PublishInvariant();
    content.ClearChanges();
    content.UnpublishInvariant();

    await _manager.SaveAsync(content, contentType, _cancellationToken);

    _contentRepository.Verify(x => x.SaveAsync(content, _cancellationToken), Times.Once);
    _fieldTypeRepository.Verify(x => x.LoadAsync(It.IsAny<IEnumerable<FieldTypeId>>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "SaveAsync: it should throw FieldValueConflictException when a unique field conflicts.")]
  public async Task Given_UniqueConflict_When_SaveAsync_Then_FieldValueConflictException()
  {
    FieldType fieldType = new(FieldTypeId.NewId(null), TestValues.UniqueName("Slug"), new StringSettings());
    FieldDefinition field = new FieldDefinitionBuilder()
      .WithFieldTypeId(fieldType.Id)
      .WithUniqueName("Slug")
      .WithIsInvariant()
      .WithIsUnique()
      .Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    contentType.SetField(field);
    contentType.ClearChanges();

    ContentLocale locale = new(TestValues.UniqueName("Home"), fieldValues: new Dictionary<Guid, FieldValue>
    {
      [field.Id] = new("home")
    }.AsReadOnly());
    Content content = new(ContentId.NewId(null), contentType, locale);
    ContentId conflictId = ContentId.NewId(null);

    SetupFieldTypes(fieldType);
    _contentQuerier.Setup(x => x.FindConflictsAsync(
        contentType.Id,
        content.Id,
        null,
        ContentStatus.Latest,
        It.IsAny<IReadOnlyDictionary<Guid, FieldValue>>(),
        _cancellationToken))
      .ReturnsAsync([new FieldValueConflict(field.Id, conflictId)]);

    FieldValueConflictException exception = await Assert.ThrowsAsync<FieldValueConflictException>(
      () => _manager.SaveAsync(content, contentType, _cancellationToken));

    Assert.Equal(content.EntityId, exception.Data["ContentId"]);
    FieldConflictFailure failure = Assert.Single((IEnumerable<FieldConflictFailure>)exception.Data["Errors"]!);
    Assert.Equal("UniqueFieldValidator", failure.ErrorCode);
    Assert.Equal("home", failure.AttemptedValue);
    FieldConflictState state = Assert.IsType<FieldConflictState>(failure.CustomState);
    Assert.Equal(conflictId.EntityId, state.ContentId);
    _contentRepository.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  private (ContentType ContentType, FieldType FieldType, FieldDefinition Field, Content Content) CreateContentWithField(
    FieldTypeSettings settings,
    string value)
  {
    FieldType fieldType = new(FieldTypeId.NewId(null), TestValues.UniqueName("Title"), settings);
    FieldDefinition field = new FieldDefinitionBuilder()
      .WithFieldTypeId(fieldType.Id)
      .WithUniqueName("Title")
      .WithIsInvariant()
      .Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    contentType.SetField(field);
    contentType.ClearChanges();

    ContentLocale locale = new(TestValues.UniqueName("Home"), fieldValues: new Dictionary<Guid, FieldValue>
    {
      [field.Id] = new(value)
    }.AsReadOnly());
    Content content = new(ContentId.NewId(null), contentType, locale);

    SetupFieldTypes(fieldType);
    return (contentType, fieldType, field, content);
  }

  private void SetupFieldTypes(params FieldType[] fieldTypes)
  {
    _fieldTypeRepository.Setup(x => x.LoadAsync(It.IsAny<IEnumerable<FieldTypeId>>(), _cancellationToken))
      .ReturnsAsync(fieldTypes);
  }
}
