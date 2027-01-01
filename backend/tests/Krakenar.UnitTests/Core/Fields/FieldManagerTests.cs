using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Fields;

[Trait(Traits.Category, Categories.Unit)]
public class FieldManagerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IFieldTypeQuerier> _fieldTypeQuerier = new();
  private readonly Mock<IFieldTypeRepository> _fieldTypeRepository = new();

  private readonly FieldManager _manager;

  public FieldManagerTests()
  {
    _cancellationToken = default;
    _manager = new FieldManager(_applicationContext.Object, _fieldTypeQuerier.Object, _fieldTypeRepository.Object);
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
