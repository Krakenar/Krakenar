using FluentValidation;
using Krakenar.Builders;
using Krakenar.Contracts.Contents;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Contents.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateContentFieldValueTests
{
  private readonly CancellationToken _cancellationToken = default;

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IContentManager> _contentManager = new();
  private readonly Mock<IContentQuerier> _contentQuerier = new();
  private readonly Mock<IContentRepository> _contentRepository = new();
  private readonly Mock<IContentTypeManager> _contentTypeManager = new();
  private readonly Mock<ILanguageManager> _languageManager = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly CreateContentCommandHandler _handler;

  public CreateContentFieldValueTests()
  {
    _handler = new CreateContentCommandHandler(
      _applicationContext.Object,
      _contentManager.Object,
      _contentQuerier.Object,
      _contentRepository.Object,
      _contentTypeManager.Object,
      _languageManager.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(new UniqueNameSettings());
    _permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    _contentManager.Setup(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), _cancellationToken)).Returns(Task.CompletedTask);
    _contentRepository.Setup(x => x.LoadAsync(It.IsAny<ContentId>(), _cancellationToken)).ReturnsAsync((Content?)null);
  }

  [Fact(DisplayName = "It should resolve field values onto the invariant by field definition id.")]
  public async Task Given_InvariantFieldValues_When_HandleAsync_Then_ResolvedOnInvariant()
  {
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Title").WithIsInvariant().Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    contentType.SetField(field);
    contentType.ClearChanges();

    CreateContentPayload payload = new("Page", "Home")
    {
      FieldValues = { [field.UniqueName.Value] = " Hello " }
    };
    ContentDto dto = new() { Id = Guid.NewGuid() };
    Content? saved = null;
    _contentTypeManager.Setup(x => x.FindAsync("Page", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);
    _contentQuerier.Setup(x => x.ReadAsync(It.IsAny<Content>(), _cancellationToken)).ReturnsAsync(dto);
    _contentManager.Setup(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), _cancellationToken))
      .Callback<Content, ContentType?, CancellationToken>((content, _, _) => saved = content)
      .Returns(Task.CompletedTask);

    await _handler.HandleAsync(new CreateContentCommand(payload), _cancellationToken);

    Assert.NotNull(saved);
    Assert.Equal("Hello", Assert.Single(saved.Invariant.FieldValues).Value.Value);
    Assert.Equal(field.Id, Assert.Single(saved.Invariant.FieldValues).Key);
  }

  [Fact(DisplayName = "It should split invariant and localized field values when a language is provided.")]
  public async Task Given_MixedFieldValues_When_HandleAsync_Then_SplitByInvariance()
  {
    FieldDefinition invariantField = new FieldDefinitionBuilder().WithUniqueName("Slug").WithIsInvariant().Build();
    FieldDefinition localeField = new FieldDefinitionBuilder().WithUniqueName("Title").WithIsInvariant(false).Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").Build();
    contentType.SetField(invariantField);
    contentType.SetField(localeField);
    contentType.ClearChanges();

    Language language = new(LanguageId.NewId(null), new Locale("en"));
    CreateContentPayload payload = new("Page", "Home")
    {
      Language = "en",
      FieldValues =
      {
        [invariantField.UniqueName.Value] = "home",
        [localeField.UniqueName.Value] = "Home"
      }
    };
    Content? saved = null;
    _contentTypeManager.Setup(x => x.FindAsync("Page", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);
    _languageManager.Setup(x => x.FindAsync("en", nameof(payload.Language), _cancellationToken)).ReturnsAsync(language);
    _contentQuerier.Setup(x => x.ReadAsync(It.IsAny<Content>(), _cancellationToken)).ReturnsAsync(new ContentDto());
    _contentManager.Setup(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), _cancellationToken))
      .Callback<Content, ContentType?, CancellationToken>((content, _, _) => saved = content)
      .Returns(Task.CompletedTask);

    await _handler.HandleAsync(new CreateContentCommand(payload), _cancellationToken);

    Assert.NotNull(saved);
    Assert.Equal("home", Assert.Single(saved.Invariant.FieldValues).Value.Value);
    Assert.Equal("Home", Assert.Single(saved.FindLocale(language.Id).FieldValues).Value.Value);
  }

  [Fact(DisplayName = "It should throw ValidationException when a field is undefined.")]
  public async Task Given_UndefinedField_When_HandleAsync_Then_ValidationException()
  {
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    CreateContentPayload payload = new("Page", "Home")
    {
      FieldValues = { ["Missing"] = "value" }
    };
    _contentTypeManager.Setup(x => x.FindAsync("Page", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new CreateContentCommand(payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e is UndefinedFieldFailure && e.ErrorCode == "FieldDefinitionValidator");
    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "It should throw ValidationException when a field value is blank.")]
  public async Task Given_BlankFieldValue_When_HandleAsync_Then_ValidationException()
  {
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Title").WithIsInvariant().Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    contentType.SetField(field);
    contentType.ClearChanges();

    CreateContentPayload payload = new("Page", "Home")
    {
      FieldValues = { [field.UniqueName.Value] = "   " }
    };
    _contentTypeManager.Setup(x => x.FindAsync("Page", nameof(payload.ContentType), _cancellationToken)).ReturnsAsync(contentType);

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new CreateContentCommand(payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "NotEmptyValidator");
    _contentManager.Verify(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
