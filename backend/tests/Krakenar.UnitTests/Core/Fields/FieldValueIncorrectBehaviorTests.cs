using FluentValidation;
using FluentValidation.Results;
using Krakenar.Builders;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Contents;
using Krakenar.Core.Contents.Commands;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Fields.Validators;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Fields;

/// <summary>
/// These tests assert the intended Field Values behaviour that the current Core implementation does not satisfy yet.
/// They are expected to fail until the gaps are fixed.
/// </summary>
[Trait(Traits.Category, Categories.Unit)]
public class FieldValueIncorrectBehaviorTests
{
  private readonly CancellationToken _cancellationToken = default;

  [Fact(DisplayName = "CustomState.Name should prefer DisplayName over UniqueName (V2 parity).")]
  public async Task Given_DisplayName_When_ValidationFails_Then_CustomStateUsesDisplayName()
  {
    FieldDefinition field = new FieldDefinitionBuilder()
      .WithUniqueName("slug")
      .WithDisplayName("Pretty Name")
      .Build();
    BooleanValueValidator validator = new(field, new BooleanSettings());

    ValidationFailure failure = Assert.Single((await validator.ValidateAsync(new FieldValue("nope"), _cancellationToken)).Errors);
    FieldSettingsState<IBooleanSettings> state = Assert.IsType<FieldSettingsState<IBooleanSettings>>(failure.CustomState);

    Assert.Equal("Pretty Name", state.Name);
  }

  [Fact(DisplayName = "SaveAsync should reject a missing required field even on draft save.")]
  public async Task Given_MissingRequiredField_When_SaveAsync_Then_ValidationException()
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

    Mock<IContentQuerier> contentQuerier = new();
    Mock<IContentRepository> contentRepository = new();
    Mock<IFieldTypeRepository> fieldTypeRepository = new();
    contentQuerier.Setup(x => x.FindIdAsync(It.IsAny<ContentTypeId>(), It.IsAny<LanguageId?>(), It.IsAny<UniqueName>(), _cancellationToken))
      .ReturnsAsync((ContentId?)null);
    fieldTypeRepository.Setup(x => x.LoadAsync(It.IsAny<IEnumerable<FieldTypeId>>(), _cancellationToken))
      .ReturnsAsync([fieldType]);

    ContentManager manager = new(
      contentQuerier.Object,
      contentRepository.Object,
      new Mock<IContentTypeRepository>().Object,
      fieldTypeRepository.Object,
      new FieldValueValidatorFactory(contentQuerier.Object));

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => manager.SaveAsync(content, contentType, _cancellationToken));

    Assert.Contains(exception.Errors, e => e.ErrorCode == "RequiredFieldValidator");
  }

  [Fact(DisplayName = "CreateContent should skip blank field values instead of rejecting them (V2 parity).")]
  public async Task Given_BlankFieldValue_When_CreateContent_Then_Skipped()
  {
    FieldDefinition field = new FieldDefinitionBuilder().WithUniqueName("Title").WithIsInvariant().Build();
    ContentType contentType = new ContentTypeBuilder().WithUniqueName("Page").WithIsInvariant().Build();
    contentType.SetField(field);
    contentType.ClearChanges();

    Mock<IApplicationContext> applicationContext = new();
    Mock<IContentManager> contentManager = new();
    Mock<IContentQuerier> contentQuerier = new();
    Mock<IContentRepository> contentRepository = new();
    Mock<IContentTypeManager> contentTypeManager = new();
    Mock<ILanguageManager> languageManager = new();
    Mock<IPermissionService> permissionService = new();
    applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(new UniqueNameSettings());
    permissionService.Setup(x => x.CheckAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    contentTypeManager.Setup(x => x.FindAsync("Page", It.IsAny<string>(), _cancellationToken)).ReturnsAsync(contentType);
    contentRepository.Setup(x => x.LoadAsync(It.IsAny<ContentId>(), _cancellationToken)).ReturnsAsync((Content?)null);
    contentQuerier.Setup(x => x.ReadAsync(It.IsAny<Content>(), _cancellationToken)).ReturnsAsync(new ContentDto());

    Content? saved = null;
    contentManager.Setup(x => x.SaveAsync(It.IsAny<Content>(), It.IsAny<ContentType>(), _cancellationToken))
      .Callback<Content, ContentType?, CancellationToken>((content, _, _) => saved = content)
      .Returns(Task.CompletedTask);

    CreateContentCommandHandler handler = new(
      applicationContext.Object,
      contentManager.Object,
      contentQuerier.Object,
      contentRepository.Object,
      contentTypeManager.Object,
      languageManager.Object,
      permissionService.Object);

    CreateContentPayload payload = new("Page", "Home")
    {
      FieldValues = { [field.UniqueName.Value] = "   " }
    };

    await handler.HandleAsync(new CreateContentCommand(payload), _cancellationToken);

    Assert.NotNull(saved);
    Assert.Empty(saved.Invariant.FieldValues);
  }
}
