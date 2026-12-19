using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;
using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.Core.Encryption;
using Krakenar.Core.Fields;
using Krakenar.Core.Fields.Settings;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Fields;

[Trait(Traits.Category, Categories.Integration)]
public class FieldDefinitionIntegrationTests : IntegrationTests
{
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IContentTypeService _contentTypeService;
  private readonly IEncryptionManager _encryptionManager;
  private readonly IFieldDefinitionService _fieldDefinitionService;
  private readonly IFieldTypeRepository _fieldTypeRepository;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ITokenManager _tokenManager;

  private ContentType _contentType = null!;
  private FieldType _stringFieldType = null!;
  private FieldType _booleanFieldType = null!;

  public FieldDefinitionIntegrationTests()
  {
    _contentTypeRepository = ServiceProvider.GetRequiredService<IContentTypeRepository>();
    _contentTypeService = ServiceProvider.GetRequiredService<IContentTypeService>();
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _fieldDefinitionService = ServiceProvider.GetRequiredService<IFieldDefinitionService>();
    _fieldTypeRepository = ServiceProvider.GetRequiredService<IFieldTypeRepository>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _stringFieldType = CreateFieldType("string", "String", "A string field.", new StringSettings(1, 100, null));
    _booleanFieldType = CreateFieldType("boolean", "Boolean", "A boolean field.", new BooleanSettings());
    await _fieldTypeRepository.SaveAsync([_stringFieldType, _booleanFieldType]);

    _contentType = CreateContentType("article", "Article", "An article.", isInvariant: false);
    await _contentTypeRepository.SaveAsync(_contentType);
  }

  [Fact(DisplayName = "It should create a new field definition.")]
  public async Task Given_NotExist_When_CreateOrReplace_Then_Created()
  {
    CreateOrReplaceFieldDefinitionPayload payload = new(_stringFieldType.EntityId.ToString(), "Title")
    {
      DisplayName = " Title ",
      Description = "  The article title.  ",
      Placeholder = " Enter a title ",
      IsRequired = true,
      IsIndexed = true
    };

    ContentTypeDto contentType = await _fieldDefinitionService.CreateOrReplaceAsync(_contentType.EntityId, payload);
    FieldDefinitionDto field = Assert.Single(contentType.Fields, x => x.UniqueName == "Title");
    Assert.True(contentType.FieldCount >= 1);
    AssertFieldDefinition(field, payload.UniqueName, "Title", "The article title.", "Enter a title", isRequired: true, isIndexed: true);
    Assert.Equal(_stringFieldType.EntityId, field.FieldType.Id);

    ContentType? persisted = await _contentTypeRepository.LoadAsync(_contentType.Id);
    Assert.NotNull(persisted);
    FieldDefinition persistedField = persisted.FindField(new Identifier("Title"));
    Assert.Equal(field.Id, persistedField.Id);
    Assert.Equal(_stringFieldType.Id, persistedField.FieldTypeId);
    Assert.True(persistedField.IsRequired);

    ContentTypeDto? read = await _contentTypeService.ReadAsync(_contentType.EntityId);
    Assert.NotNull(read);
    Assert.Contains(read.Fields, x => x.Id == field.Id && x.UniqueName == "Title");
  }

  [Fact(DisplayName = "It should replace an existing field definition.")]
  public async Task Given_Exist_When_CreateOrReplace_Then_Replaced()
  {
    FieldDefinition existing = await SeedFieldAsync("Slug", isRequired: false);

    CreateOrReplaceFieldDefinitionPayload payload = new(_stringFieldType.EntityId.ToString(), "Permalink")
    {
      DisplayName = "Permalink",
      Description = "Replaced description.",
      IsRequired = true,
      IsUnique = true
    };

    ContentTypeDto contentType = await _fieldDefinitionService.CreateOrReplaceAsync(_contentType.EntityId, payload, existing.Id);
    FieldDefinitionDto field = Assert.Single(contentType.Fields, x => x.Id == existing.Id);
    Assert.Equal(existing.Id, field.Id);
    Assert.Equal("Permalink", field.UniqueName);
    Assert.Equal("Permalink", field.DisplayName);
    Assert.Equal("Replaced description.", field.Description);
    Assert.True(field.IsRequired);
    Assert.True(field.IsUnique);
    Assert.Equal(_stringFieldType.EntityId, field.FieldType.Id);

    ContentType? persisted = await _contentTypeRepository.LoadAsync(_contentType.Id);
    Assert.NotNull(persisted);
    Assert.False(persisted.HasField(new Identifier("Slug")));
    Assert.True(persisted.HasField(new Identifier("Permalink")));
  }

  [Fact(DisplayName = "It should update an existing field definition.")]
  public async Task Given_Exist_When_Update_Then_Updated()
  {
    FieldDefinition existing = await SeedFieldAsync("Summary");

    UpdateFieldDefinitionPayload payload = new()
    {
      UniqueName = "Excerpt",
      DisplayName = new Optional<string>(" Excerpt "),
      Description = new Optional<string>("  Short summary.  "),
      Placeholder = new Optional<string>(" Write an excerpt "),
      IsRequired = true,
      IsIndexed = true
    };

    ContentTypeDto contentType = await _fieldDefinitionService.UpdateAsync(_contentType.EntityId, existing.Id, payload);
    FieldDefinitionDto field = Assert.Single(contentType.Fields, x => x.Id == existing.Id);
    Assert.Equal("Excerpt", field.UniqueName);
    Assert.Equal("Excerpt", field.DisplayName);
    Assert.Equal("Short summary.", field.Description);
    Assert.Equal("Write an excerpt", field.Placeholder);
    Assert.True(field.IsRequired);
    Assert.True(field.IsIndexed);
    Assert.Equal(_stringFieldType.EntityId, field.FieldType.Id);

    ContentType? persisted = await _contentTypeRepository.LoadAsync(_contentType.Id);
    Assert.NotNull(persisted);
    Assert.Equal("Excerpt", persisted.FindField(existing.Id).UniqueName.Value);
  }

  [Fact(DisplayName = "It should delete an existing field definition.")]
  public async Task Given_Exist_When_Delete_Then_Deleted()
  {
    FieldDefinition existing = await SeedFieldAsync("Disposable");

    ContentTypeDto contentType = await _fieldDefinitionService.DeleteAsync(_contentType.EntityId, existing.Id);
    Assert.DoesNotContain(contentType.Fields, x => x.Id == existing.Id);

    ContentType? persisted = await _contentTypeRepository.LoadAsync(_contentType.Id);
    Assert.NotNull(persisted);
    Assert.False(persisted.HasField(existing.Id));

    ContentTypeDto? read = await _contentTypeService.ReadAsync(_contentType.EntityId);
    Assert.NotNull(read);
    Assert.DoesNotContain(read.Fields, x => x.Id == existing.Id);
  }

  [Fact(DisplayName = "It should swap two field definitions.")]
  public async Task Given_TwoFields_When_Swap_Then_OrderSwapped()
  {
    FieldDefinition first = await SeedFieldAsync("First");
    FieldDefinition second = await SeedFieldAsync("Second");

    ContentTypeDto contentType = await _fieldDefinitionService.SwapAsync(
      _contentType.EntityId,
      new SwapFieldDefinitionsPayload("First", "Second"));

    FieldDefinitionDto[] ordered = [.. contentType.Fields.Where(x => x.Id == first.Id || x.Id == second.Id).OrderBy(x => x.Order)];
    Assert.Equal(2, ordered.Length);
    Assert.Equal(second.Id, ordered[0].Id);
    Assert.Equal(first.Id, ordered[1].Id);

    ContentType? persisted = await _contentTypeRepository.LoadAsync(_contentType.Id);
    Assert.NotNull(persisted);
    Assert.Equal([second.Id, first.Id], persisted.Fields.Where(x => x.Id == first.Id || x.Id == second.Id).Select(x => x.Id));
  }

  [Fact(DisplayName = "It should throw FieldUniqueNameAlreadyUsedException when creating a field with a used unique name.")]
  public async Task Given_UniqueNameConflict_When_CreateOrReplace_Then_FieldUniqueNameAlreadyUsedException()
  {
    FieldDefinition existing = await SeedFieldAsync("Conflict");

    CreateOrReplaceFieldDefinitionPayload payload = new(_stringFieldType.EntityId.ToString(), "Conflict");

    FieldUniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<FieldUniqueNameAlreadyUsedException>(
      () => _fieldDefinitionService.CreateOrReplaceAsync(_contentType.EntityId, payload));

    Assert.Equal(Context.RealmId?.ToGuid(), exception.Data["RealmId"]);
    Assert.Equal(_contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal(existing.Id, exception.Data["ConflictId"]);
    Assert.Equal("Conflict", exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(FieldDefinition.UniqueName), exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "It should throw FieldTypeCannotBeChangedException when replacing with a different field type.")]
  public async Task Given_DifferentFieldType_When_CreateOrReplace_Then_FieldTypeCannotBeChangedException()
  {
    FieldDefinition existing = await SeedFieldAsync("Typed");

    CreateOrReplaceFieldDefinitionPayload payload = new(_booleanFieldType.EntityId.ToString(), "Typed");

    FieldTypeCannotBeChangedException exception = await Assert.ThrowsAsync<FieldTypeCannotBeChangedException>(
      () => _fieldDefinitionService.CreateOrReplaceAsync(_contentType.EntityId, payload, existing.Id));

    Assert.Equal(_contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal(existing.Id, exception.Data["FieldDefinitionId"]);
    Assert.Equal(_stringFieldType.Id.EntityId, exception.Data["ExpectedFieldTypeId"]);
    Assert.Equal(_booleanFieldType.Id.EntityId, exception.Data["AttemptedFieldTypeId"]);
    Assert.Equal(nameof(FieldDefinition.FieldTypeId), exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "It should throw FieldDefinitionNotFoundException when deleting a missing field.")]
  public async Task Given_MissingField_When_Delete_Then_FieldDefinitionNotFoundException()
  {
    Guid missingId = Guid.NewGuid();

    FieldDefinitionNotFoundException exception = await Assert.ThrowsAsync<FieldDefinitionNotFoundException>(
      () => _fieldDefinitionService.DeleteAsync(_contentType.EntityId, missingId));

    Assert.Equal(_contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal(missingId.ToString(), exception.Data["AttemptedValue"]);
    Assert.Equal("FieldId", exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "It should throw FieldDefinitionNotFoundException when swapping a missing field.")]
  public async Task Given_MissingField_When_Swap_Then_FieldDefinitionNotFoundException()
  {
    await SeedFieldAsync("Only");

    FieldDefinitionNotFoundException exception = await Assert.ThrowsAsync<FieldDefinitionNotFoundException>(
      () => _fieldDefinitionService.SwapAsync(_contentType.EntityId, new SwapFieldDefinitionsPayload("Only", "Missing")));

    Assert.Equal(_contentType.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal("Missing", exception.Data["AttemptedValue"]);
    Assert.Equal("Second", exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the content type does not exist.")]
  public async Task Given_MissingContentType_When_CreateOrReplace_Then_EntityNotFoundException()
  {
    CreateOrReplaceFieldDefinitionPayload payload = new(_stringFieldType.EntityId.ToString(), "Title");

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _fieldDefinitionService.CreateOrReplaceAsync(Guid.NewGuid(), payload));
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the field type does not exist.")]
  public async Task Given_MissingFieldType_When_CreateOrReplace_Then_EntityNotFoundException()
  {
    CreateOrReplaceFieldDefinitionPayload payload = new(Guid.NewGuid().ToString(), "Title");

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _fieldDefinitionService.CreateOrReplaceAsync(_contentType.EntityId, payload));
  }

  [Fact(DisplayName = "It should throw IncompatibleFieldDefinitionException when adding a variant field to an invariant content type.")]
  public async Task Given_InvariantContentType_When_CreateVariantField_Then_IncompatibleFieldDefinitionException()
  {
    ContentType invariant = CreateContentType("settings", "Settings", "Settings.", isInvariant: true);
    await _contentTypeRepository.SaveAsync(invariant);

    CreateOrReplaceFieldDefinitionPayload payload = new(_stringFieldType.EntityId.ToString(), "Locale")
    {
      IsInvariant = false
    };

    IncompatibleFieldDefinitionException exception = await Assert.ThrowsAsync<IncompatibleFieldDefinitionException>(
      () => _fieldDefinitionService.CreateOrReplaceAsync(invariant.EntityId, payload));

    Assert.Equal(invariant.EntityId, exception.Data["ContentTypeId"]);
    Assert.Equal(nameof(FieldDefinition.IsInvariant), exception.Data["PropertyName"]);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when mutating a content type from another realm.")]
  public async Task Given_OtherRealmContentType_When_CreateOrReplace_Then_EntityNotFoundException()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    ContentType foreign = await SaveContentTypeInRealmAsync(otherRealm, "foreign");

    CreateOrReplaceFieldDefinitionPayload payload = new(_stringFieldType.EntityId.ToString(), "Title");

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _fieldDefinitionService.CreateOrReplaceAsync(foreign.EntityId, payload));

    await UseRealmAsync(otherRealm);
    ContentType? persisted = await _contentTypeRepository.LoadAsync(foreign.Id);
    Assert.NotNull(persisted);
    Assert.Empty(persisted.Fields);
  }

  [Fact(DisplayName = "It should allow field unique names that differ only by casing.")]
  public async Task Given_DifferentCasing_When_CreateOrReplace_Then_BothCreated()
  {
    await _fieldDefinitionService.CreateOrReplaceAsync(
      _contentType.EntityId,
      new CreateOrReplaceFieldDefinitionPayload(_stringFieldType.EntityId.ToString(), "Cased"));

    ContentTypeDto contentType = await _fieldDefinitionService.CreateOrReplaceAsync(
      _contentType.EntityId,
      new CreateOrReplaceFieldDefinitionPayload(_stringFieldType.EntityId.ToString(), "cased"));

    Assert.Contains(contentType.Fields, x => x.UniqueName == "Cased");
    Assert.Contains(contentType.Fields, x => x.UniqueName == "cased");
  }

  [Fact(DisplayName = "It should return field definitions when reading the content type.")]
  public async Task Given_Fields_When_ReadContentType_Then_FieldsReturned()
  {
    FieldDefinition field = await SeedFieldAsync("Headline", displayName: "Headline");

    ContentTypeDto? contentType = await _contentTypeService.ReadAsync(_contentType.EntityId);
    Assert.NotNull(contentType);
    FieldDefinitionDto dto = Assert.Single(contentType.Fields, x => x.Id == field.Id);
    Assert.Equal("Headline", dto.UniqueName);
    Assert.Equal("Headline", dto.DisplayName);
    Assert.Equal(_stringFieldType.EntityId, dto.FieldType.Id);
    Assert.True(contentType.FieldCount >= 1);
  }

  private async Task<FieldDefinition> SeedFieldAsync(string uniqueName, string? displayName = null, bool isRequired = false)
  {
    ContentType contentType = await _contentTypeRepository.LoadAsync(_contentType.Id)
      ?? throw new InvalidOperationException("The content type was not found.");

    FieldDefinition field = new FieldDefinitionBuilder()
      .WithFieldTypeId(_stringFieldType.Id)
      .WithUniqueName(uniqueName)
      .WithDisplayName(displayName ?? uniqueName)
      .WithIsRequired(isRequired)
      .Build();
    contentType.SetField(field, Context.Timestamp, Context.Party);
    await _contentTypeRepository.SaveAsync(contentType);
    return field;
  }

  private ContentType CreateContentType(string uniqueName, string displayName, string description, bool isInvariant)
  {
    return new ContentTypeBuilder()
      .WithRealm(Context.Realm!)
      .WithUniqueName(uniqueName)
      .WithIsInvariant(isInvariant)
      .WithDisplayName(displayName)
      .WithDescription(description)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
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

  private static void AssertFieldDefinition(
    FieldDefinitionDto field,
    string uniqueName,
    string? displayName,
    string? description,
    string? placeholder,
    bool isRequired = false,
    bool isIndexed = false,
    bool isUnique = false,
    bool isInvariant = false)
  {
    Assert.Equal(uniqueName, field.UniqueName);
    Assert.Equal(displayName, field.DisplayName);
    Assert.Equal(description, field.Description);
    Assert.Equal(placeholder, field.Placeholder);
    Assert.Equal(isRequired, field.IsRequired);
    Assert.Equal(isIndexed, field.IsIndexed);
    Assert.Equal(isUnique, field.IsUnique);
    Assert.Equal(isInvariant, field.IsInvariant);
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

  private async Task<ContentType> SaveContentTypeInRealmAsync(Realm realm, string uniqueName)
  {
    Realm original = Context.Realm!;
    await UseRealmAsync(realm);

    ContentType contentType = CreateContentType(uniqueName, "Foreign", "Foreign content type.", isInvariant: false);
    await _contentTypeRepository.SaveAsync(contentType);

    await UseRealmAsync(original);
    return contentType;
  }

  private async Task UseRealmAsync(Realm realm)
  {
    Context.Realm = realm;
    ResolvedRealm? resolved = await _realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
  }
}
