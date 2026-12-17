using Krakenar.Contracts;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Encryption;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Fields;

[Trait(Traits.Category, Categories.Integration)]
public class FieldTypeIntegrationTests : IntegrationTests
{
  private readonly IEncryptionManager _encryptionManager;
  private readonly IFieldTypeRepository _fieldTypeRepository;
  private readonly IFieldTypeService _fieldTypeService;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ITokenManager _tokenManager;

  private FieldType _fieldType = null!;

  public FieldTypeIntegrationTests()
  {
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _fieldTypeRepository = ServiceProvider.GetRequiredService<IFieldTypeRepository>();
    _fieldTypeService = ServiceProvider.GetRequiredService<IFieldTypeService>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _fieldType = CreateFieldType("boolean", "Boolean", "A boolean field.", new BooleanSettings());
    await _fieldTypeRepository.SaveAsync(_fieldType);
  }

  [Fact(DisplayName = "It should create a new field type.")]
  public async Task Given_NotExist_When_CreateOrReplace_Then_Created()
  {
    CreateOrReplaceFieldTypePayload payload = new()
    {
      UniqueName = "string-field",
      DisplayName = " String Field ",
      Description = "  Free-form text.  ",
      String = new StringSettingsDto(1, 64, "^[a-z]+$")
    };

    Guid id = Guid.NewGuid();
    CreateOrReplaceFieldTypeResult result = await _fieldTypeService.CreateOrReplaceAsync(payload, id);
    Assert.True(result.Created);

    FieldTypeDto fieldType = result.FieldType;
    AssertFieldType(fieldType, id, "string-field", "String Field", "Free-form text.", DataType.String);
    Assert.NotNull(fieldType.String);
    Assert.Equal(1, fieldType.String.MinimumLength);
    Assert.Equal(64, fieldType.String.MaximumLength);
    Assert.Equal("^[a-z]+$", fieldType.String.Pattern);
    Assert.True(fieldType.Version >= 2);

    FieldType? persisted = await _fieldTypeRepository.LoadAsync("string-field");
    Assert.NotNull(persisted);
    Assert.Equal(id, persisted.EntityId);
    Assert.Equal("string-field", persisted.UniqueName.Value);
    Assert.Equal("String Field", persisted.DisplayName?.Value);
    Assert.Equal("Free-form text.", persisted.Description?.Value);
    Assert.Equal(DataType.String, persisted.DataType);
    StringSettings settings = Assert.IsType<StringSettings>(persisted.Settings);
    Assert.Equal(1, settings.MinimumLength);
    Assert.Equal(64, settings.MaximumLength);
    Assert.Equal("^[a-z]+$", settings.Pattern);
  }

  [Fact(DisplayName = "It should replace an existing field type.")]
  public async Task Given_Exist_When_CreateOrReplace_Then_Replaced()
  {
    CreateOrReplaceFieldTypePayload payload = new()
    {
      UniqueName = "boolean-flag",
      DisplayName = "Boolean flag",
      Description = "Yes or no.",
      Boolean = new BooleanSettingsDto()
    };

    CreateOrReplaceFieldTypeResult result = await _fieldTypeService.CreateOrReplaceAsync(payload, _fieldType.EntityId);
    Assert.False(result.Created);

    AssertFieldType(result.FieldType, _fieldType.EntityId, "boolean-flag", "Boolean flag", "Yes or no.", DataType.Boolean);
    Assert.NotNull(result.FieldType.Boolean);

    FieldType? persisted = await _fieldTypeRepository.LoadAsync("boolean-flag");
    Assert.NotNull(persisted);
    Assert.Equal(_fieldType.EntityId, persisted.EntityId);
    Assert.Null(await _fieldTypeRepository.LoadAsync("boolean"));
  }

  [Fact(DisplayName = "It should update an existing field type.")]
  public async Task Given_Exist_When_Update_Then_Updated()
  {
    UpdateFieldTypePayload payload = new()
    {
      UniqueName = "boolean-updated",
      DisplayName = new Optional<string>(" Updated Boolean "),
      Description = new Optional<string>("  Updated description.  "),
      Boolean = new BooleanSettingsDto()
    };

    FieldTypeDto fieldType = await _fieldTypeService.UpdateAsync(_fieldType.EntityId, payload);
    AssertFieldType(fieldType, _fieldType.EntityId, "boolean-updated", "Updated Boolean", "Updated description.", DataType.Boolean);
    Assert.NotNull(fieldType.Boolean);

    FieldType? persisted = await _fieldTypeRepository.LoadAsync(_fieldType.Id);
    Assert.NotNull(persisted);
    Assert.Equal("boolean-updated", persisted.UniqueName.Value);
    Assert.Equal("Updated Boolean", persisted.DisplayName?.Value);
    Assert.Equal("Updated description.", persisted.Description?.Value);
    Assert.IsType<BooleanSettings>(persisted.Settings);
  }

  [Fact(DisplayName = "It should delete an existing field type.")]
  public async Task Given_Exist_When_Delete_Then_Deleted()
  {
    FieldTypeDto fieldType = await _fieldTypeService.DeleteAsync(_fieldType.EntityId);
    Assert.Equal(_fieldType.EntityId, fieldType.Id);
    Assert.Equal("boolean", fieldType.UniqueName);

    Assert.Null(await _fieldTypeService.ReadAsync(_fieldType.EntityId));
    Assert.Null(await _fieldTypeRepository.LoadAsync("boolean"));
  }

  [Fact(DisplayName = "It should return the correct field type when found by id.")]
  public async Task Given_Id_When_Read_Then_Found()
  {
    FieldTypeDto? fieldType = await _fieldTypeService.ReadAsync(_fieldType.EntityId);
    Assert.NotNull(fieldType);
    AssertFieldType(fieldType, _fieldType.EntityId, "boolean", "Boolean", "A boolean field.", DataType.Boolean);
    Assert.NotNull(fieldType.Boolean);
  }

  [Fact(DisplayName = "It should return the correct field type when found by unique name.")]
  public async Task Given_UniqueName_When_Read_Then_Found()
  {
    FieldTypeDto? fieldType = await _fieldTypeService.ReadAsync(uniqueName: "BOOLEAN");
    Assert.NotNull(fieldType);
    Assert.Equal(_fieldType.EntityId, fieldType.Id);
    Assert.Equal("boolean", fieldType.UniqueName);
  }

  [Fact(DisplayName = "It should return null when field type was not found.")]
  public async Task Given_NotExist_When_Read_Then_NullReturned()
  {
    Assert.Null(await _fieldTypeService.ReadAsync(Guid.NewGuid()));
    Assert.Null(await _fieldTypeService.ReadAsync(uniqueName: "missing"));
  }

  [Fact(DisplayName = "It should return the correct search results.")]
  public async Task Given_FieldTypes_When_Search_Then_CorrectResults()
  {
    FieldType number = CreateFieldType("number", "Number", "Numeric score.", new NumberSettings(0, 10, 1));
    FieldType tags = CreateFieldType("tags", "Tags", "Tag list.", new TagsSettings());
    FieldType text = CreateFieldType("text", "Text", "Plain text.", new StringSettings(1, 32, null));
    await _fieldTypeRepository.SaveAsync([number, tags, text]);

    SearchFieldTypesPayload payload = new()
    {
      Ids = [_fieldType.EntityId, number.EntityId, tags.EntityId, text.EntityId],
      Search = new TextSearch(["boolean"], SearchMode.All),
      DataType = DataType.Boolean,
      Sort = [new SortOption<FieldTypeSort>(FieldTypeSort.UniqueName, SortDirection.Ascending)],
      Offset = 0,
      Limit = 10
    };
    SearchResults<FieldTypeDto> results = await _fieldTypeService.SearchAsync(payload);
    Assert.Equal(1, results.Total);
    Assert.Equal(_fieldType.EntityId, Assert.Single(results.Items).Id);

    payload = new()
    {
      Ids = [number.EntityId, tags.EntityId, text.EntityId],
      Sort = [new SortOption<FieldTypeSort>(FieldTypeSort.UniqueName, SortDirection.Ascending)],
      Offset = 1,
      Limit = 1
    };
    results = await _fieldTypeService.SearchAsync(payload);
    Assert.Equal(3, results.Total);
    Assert.Equal(tags.EntityId, Assert.Single(results.Items).Id);
  }

  [Fact(DisplayName = "It should return an empty search result when no field type matches.")]
  public async Task Given_NoMatch_When_Search_Then_EmptyResults()
  {
    SearchResults<FieldTypeDto> results = await _fieldTypeService.SearchAsync(new SearchFieldTypesPayload
    {
      Search = new TextSearch(["zzzz"], SearchMode.All),
      Limit = 10
    });
    Assert.Equal(0, results.Total);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException when creating a field type with a used unique name.")]
  public async Task Given_UniqueNameConflict_When_CreateOrReplace_Then_UniqueNameAlreadyUsedException()
  {
    CreateOrReplaceFieldTypePayload payload = new("BOOLEAN") { Boolean = new BooleanSettingsDto() };
    Guid id = Guid.NewGuid();

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _fieldTypeService.CreateOrReplaceAsync(payload, id));
    AssertUniqueNameConflict(exception, id, _fieldType.EntityId, "BOOLEAN");
  }

  [Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException when replacing a field type with a used unique name.")]
  public async Task Given_UniqueNameConflict_When_Replace_Then_UniqueNameAlreadyUsedException()
  {
    FieldType other = CreateFieldType("other", "Other", "Other field.", new BooleanSettings());
    await _fieldTypeRepository.SaveAsync(other);

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _fieldTypeService.CreateOrReplaceAsync(new CreateOrReplaceFieldTypePayload("BOOLEAN") { Boolean = new BooleanSettingsDto() }, other.EntityId));
    AssertUniqueNameConflict(exception, other.EntityId, _fieldType.EntityId, "BOOLEAN");
  }

  [Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException when updating a field type with a used unique name.")]
  public async Task Given_UniqueNameConflict_When_Update_Then_UniqueNameAlreadyUsedException()
  {
    FieldType other = CreateFieldType("other", "Other", "Other field.", new TagsSettings());
    await _fieldTypeRepository.SaveAsync(other);

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _fieldTypeService.UpdateAsync(other.EntityId, new UpdateFieldTypePayload { UniqueName = "BOOLEAN" }));
    AssertUniqueNameConflict(exception, other.EntityId, _fieldType.EntityId, "BOOLEAN");
  }

  [Fact(DisplayName = "It should throw TooManyResultsException when multiple field types were read.")]
  public async Task Given_MultipleResults_When_Read_Then_TooManyResultsException()
  {
    FieldType other = CreateFieldType("other", "Other", "Other field.", new TagsSettings());
    await _fieldTypeRepository.SaveAsync(other);

    TooManyResultsException<FieldTypeDto> exception = await Assert.ThrowsAsync<TooManyResultsException<FieldTypeDto>>(
      () => _fieldTypeService.ReadAsync(_fieldType.EntityId, other.UniqueName.Value));
    Assert.Equal(1, exception.Data["ExpectedCount"]);
    Assert.Equal(2, exception.Data["ActualCount"]);
  }

  [Fact(DisplayName = "It should not return a field type from another realm.")]
  public async Task Given_OtherRealmFieldType_When_Read_Then_NullReturned()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    FieldType foreign = await SaveFieldTypeInRealmAsync(otherRealm, "foreign");

    Assert.Null(await _fieldTypeService.ReadAsync(foreign.EntityId));
    Assert.Null(await _fieldTypeService.ReadAsync(uniqueName: foreign.UniqueName.Value));

    SearchResults<FieldTypeDto> results = await _fieldTypeService.SearchAsync(new SearchFieldTypesPayload { Limit = 10 });
    Assert.DoesNotContain(results.Items, item => item.Id == foreign.EntityId);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when updating a field type from another realm.")]
  public async Task Given_OtherRealmFieldType_When_Update_Then_EntityNotFoundException()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    FieldType foreign = await SaveFieldTypeInRealmAsync(otherRealm, "foreign");

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _fieldTypeService.UpdateAsync(foreign.EntityId, new UpdateFieldTypePayload { DisplayName = new Optional<string>("Hijacked") }));

    await UseRealmAsync(otherRealm);
    FieldType? persisted = await _fieldTypeRepository.LoadAsync(foreign.Id);
    Assert.NotNull(persisted);
    Assert.Equal("Foreign", persisted.DisplayName?.Value);
  }

  [Fact(DisplayName = "It should create a field type when the same unique name exists in another realm.")]
  public async Task Given_SameUniqueNameInOtherRealm_When_CreateOrReplace_Then_Created()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    await SaveFieldTypeInRealmAsync(otherRealm, "shared");

    CreateOrReplaceFieldTypeResult result = await _fieldTypeService.CreateOrReplaceAsync(
      new CreateOrReplaceFieldTypePayload("shared") { Boolean = new BooleanSettingsDto() });
    Assert.True(result.Created);
    Assert.Equal("shared", result.FieldType.UniqueName);
  }

  private FieldType CreateFieldType(string uniqueName, string displayName, string description, FieldTypeSettings settings)
  {
    FieldType fieldType = new(
      FieldTypeId.NewId(Context.RealmId),
      new UniqueName(Context.UniqueNameSettings, uniqueName),
      settings,
      Context.Timestamp,
      Context.Party);
    fieldType.Update(
      new Optional<DisplayName>(new DisplayName(displayName)),
      new Optional<Description>(new Description(description)),
      Context.Timestamp,
      Context.Party);
    return fieldType;
  }

  private void AssertFieldType(
    FieldTypeDto fieldType,
    Guid id,
    string uniqueName,
    string? displayName,
    string? description,
    DataType dataType)
  {
    Assert.Equal(id, fieldType.Id);
    Assert.Equal(uniqueName, fieldType.UniqueName);
    Assert.Equal(displayName, fieldType.DisplayName);
    Assert.Equal(description, fieldType.Description);
    Assert.Equal(dataType, fieldType.DataType);
    Assert.Equal(Context.Realm?.Id.ToGuid(), fieldType.Realm?.Id);
    AssertActor(fieldType.CreatedBy);
    Assert.Equal(Context.Timestamp.ToUniversalTime(), fieldType.CreatedOn, TimeSpan.FromSeconds(10));
  }

  private static void AssertActor(ActorDto actor)
  {
    Assert.Equal(ActorType.User, actor.Type);
    Assert.Equal("admin", actor.DisplayName);
  }

  private void AssertUniqueNameConflict(UniqueNameAlreadyUsedException exception, Guid entityId, Guid conflictId, string uniqueName)
  {
    Assert.Equal(Context.RealmId, exception.Data["RealmId"]);
    Assert.Equal(FieldType.EntityType, exception.Data["EntityType"]);
    Assert.Equal(entityId, exception.Data["EntityId"]);
    Assert.Equal(conflictId, exception.Data["ConflictId"]);
    Assert.Equal(uniqueName, exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(FieldType.UniqueName), exception.Data["PropertyName"]);
  }

  private async Task<Realm> CreateRealmAsync(string uniqueSlug)
  {
    Realm realm = new(
      RealmId.NewId(),
      new Slug(uniqueSlug),
      new SigningKey(_encryptionManager.Encrypt(_tokenManager.GenerateSecret())),
      new UniqueNameSettings(),
      new PasswordSettings(),
      requireUniqueEmail: true,
      requireConfirmedAccount: true,
      Context.Timestamp,
      Context.Party);
    await _realmRepository.SaveAsync(realm);
    return realm;
  }

  private async Task<FieldType> SaveFieldTypeInRealmAsync(Realm realm, string uniqueName)
  {
    Realm original = Context.Realm!;
    await UseRealmAsync(realm);

    FieldType fieldType = CreateFieldType(uniqueName, "Foreign", "Foreign field type.", new BooleanSettings());
    await _fieldTypeRepository.SaveAsync(fieldType);

    await UseRealmAsync(original);
    return fieldType;
  }

  private async Task UseRealmAsync(Realm realm)
  {
    Context.Realm = realm;
    ResolvedRealm? resolved = await _realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
  }
}
