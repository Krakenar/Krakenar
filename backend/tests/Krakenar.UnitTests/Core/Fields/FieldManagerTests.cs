using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Fields;

[Trait(Traits.Category, Categories.Unit)]
public class FieldManagerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IFieldTypeQuerier> _fieldTypeQuerier = new();
  private readonly Mock<IFieldTypeRepository> _fieldTypeRepository = new();

  private readonly FieldManager _manager;

  public FieldManagerTests()
  {
    _manager = new FieldManager(_applicationContext.Object, _fieldTypeQuerier.Object, _fieldTypeRepository.Object);
  }

  [Fact(DisplayName = "CreateSettings(CreateOrReplace): it should create settings from exactly one payload property.")]
  public void Given_CreateOrReplacePayload_When_CreateSettings_Then_SettingsCreated()
  {
    CreateOrReplaceFieldTypePayload payload = new("Skills")
    {
      Number = new NumberSettingsDto(0, 10, 1)
    };

    FieldTypeSettings settings = _manager.CreateSettings(payload);

    NumberSettings number = Assert.IsType<NumberSettings>(settings);
    Assert.Equal(0, number.MinimumValue);
    Assert.Equal(10, number.MaximumValue);
    Assert.Equal(1, number.Step);
  }

  [Fact(DisplayName = "CreateSettings(CreateOrReplace): it should throw InvalidOperationException when zero or multiple settings are set.")]
  public void Given_InvalidSettingsCount_When_CreateSettings_Then_InvalidOperationException()
  {
    Assert.Throws<InvalidOperationException>(() => _manager.CreateSettings(new CreateOrReplaceFieldTypePayload("Skills")));
    Assert.Throws<InvalidOperationException>(() => _manager.CreateSettings(new CreateOrReplaceFieldTypePayload("Skills")
    {
      Boolean = new BooleanSettingsDto(),
      Tags = new TagsSettingsDto()
    }));
  }

  [Fact(DisplayName = "CreateSettings(Update): it should return null when no settings are provided.")]
  public void Given_EmptyUpdatePayload_When_CreateSettings_Then_Null()
  {
    Assert.Null(_manager.CreateSettings(new UpdateFieldTypePayload()));
  }

  [Fact(DisplayName = "CreateSettings(Update): it should create Select settings from the DTO.")]
  public void Given_SelectUpdatePayload_When_CreateSettings_Then_SelectSettingsCreated()
  {
    UpdateFieldTypePayload payload = new()
    {
      Select = new SelectSettingsDto([new SelectOptionDto("Architecture", "arch")], isMultiple: true)
    };

    FieldTypeSettings? settings = _manager.CreateSettings(payload);

    SelectSettings select = Assert.IsType<SelectSettings>(settings);
    Assert.True(select.IsMultiple);
    Assert.Equal("Architecture", Assert.Single(select.Options).Text);
  }

  [Fact(DisplayName = "FindAsync: it should load by entity id when the value is a Guid.")]
  public async Task Given_Guid_When_FindAsync_Then_LoadedById()
  {
    Guid entityId = Guid.NewGuid();
    FieldTypeId fieldTypeId = new(realmId: null, entityId);
    FieldType fieldType = new(fieldTypeId, new UniqueName(_uniqueNameSettings, "Skills"), new BooleanSettings());
    _fieldTypeRepository.Setup(x => x.LoadAsync(fieldTypeId, _cancellationToken)).ReturnsAsync(fieldType);

    FieldType result = await _manager.FindAsync(entityId.ToString(), "FieldType", _cancellationToken);

    Assert.Same(fieldType, result);
  }

  [Fact(DisplayName = "FindAsync: it should load by unique name when the value is not a Guid.")]
  public async Task Given_UniqueName_When_FindAsync_Then_LoadedByUniqueName()
  {
    FieldType fieldType = new(FieldTypeId.NewId(null), new UniqueName(_uniqueNameSettings, "Skills"), new TagsSettings());
    _fieldTypeRepository.Setup(x => x.LoadAsync("Skills", _cancellationToken)).ReturnsAsync(fieldType);

    FieldType result = await _manager.FindAsync("Skills", "FieldType", _cancellationToken);

    Assert.Same(fieldType, result);
  }

  [Fact(DisplayName = "FindAsync: it should throw EntityNotFoundException when no field type matches.")]
  public async Task Given_Missing_When_FindAsync_Then_EntityNotFoundException()
  {
    _fieldTypeRepository.Setup(x => x.LoadAsync("Missing", _cancellationToken)).ReturnsAsync((FieldType?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(() => _manager.FindAsync("Missing", "FieldType", _cancellationToken));
  }

  [Fact(DisplayName = "SaveAsync: it should save the field type when no unique name conflict exists.")]
  public async Task Given_NoConflict_When_SaveAsync_Then_Saved()
  {
    FieldType fieldType = new(FieldTypeId.NewId(null), new UniqueName(_uniqueNameSettings, "Skills"), new BooleanSettings());
    _fieldTypeQuerier.Setup(x => x.FindIdAsync("Skills", _cancellationToken)).ReturnsAsync((FieldTypeId?)null);

    await _manager.SaveAsync(fieldType, _cancellationToken);

    _fieldTypeRepository.Verify(x => x.SaveAsync(fieldType, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should throw UniqueNameAlreadyUsedException when another field type uses the same unique name.")]
  public async Task Given_Conflict_When_SaveAsync_Then_UniqueNameAlreadyUsedException()
  {
    FieldType fieldType = new(FieldTypeId.NewId(null), new UniqueName(_uniqueNameSettings, "Skills"), new BooleanSettings());
    FieldTypeId conflictId = FieldTypeId.NewId(null);
    _fieldTypeQuerier.Setup(x => x.FindIdAsync("Skills", _cancellationToken)).ReturnsAsync(conflictId);

    await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(() => _manager.SaveAsync(fieldType, _cancellationToken));

    _fieldTypeRepository.Verify(x => x.SaveAsync(It.IsAny<FieldType>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
