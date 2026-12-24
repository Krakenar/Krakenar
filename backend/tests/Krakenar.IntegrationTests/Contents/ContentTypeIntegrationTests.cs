using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.Core.Encryption;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Contents;

[Trait(Traits.Category, Categories.Integration)]
public class ContentTypeIntegrationTests : IntegrationTests
{
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IContentTypeService _contentTypeService;
  private readonly IEncryptionManager _encryptionManager;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ITokenManager _tokenManager;

  private ContentType _contentType = null!;

  public ContentTypeIntegrationTests()
  {
    _contentTypeRepository = ServiceProvider.GetRequiredService<IContentTypeRepository>();
    _contentTypeService = ServiceProvider.GetRequiredService<IContentTypeService>();
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _contentType = CreateContentType("blog-post", "Blog Post", "A blog post content type.", isInvariant: false);
    await _contentTypeRepository.SaveAsync(_contentType);
  }

  [Fact(DisplayName = "It should create a new content type.")]
  public async Task Given_NotExist_When_CreateOrReplace_Then_Created()
  {
    CreateOrReplaceContentTypePayload payload = new()
    {
      IsInvariant = true,
      UniqueName = "article",
      DisplayName = " Article ",
      Description = "  Localized article.  "
    };

    Guid id = Guid.NewGuid();
    CreateOrReplaceContentTypeResult result = await _contentTypeService.CreateOrReplaceAsync(payload, id);
    Assert.True(result.Created);

    ContentTypeDto contentType = result.ContentType;
    AssertContentType(contentType, id, true, "article", "Article", "Localized article.");
    Assert.True(contentType.Version >= 2);

    ContentType? persisted = await _contentTypeRepository.LoadAsync("article");
    Assert.NotNull(persisted);
    Assert.Equal(id, persisted.EntityId);
    Assert.True(persisted.IsInvariant);
    Assert.Equal("article", persisted.UniqueName.Value);
    Assert.Equal("Article", persisted.DisplayName?.Value);
    Assert.Equal("Localized article.", persisted.Description?.Value);
  }

  [Fact(DisplayName = "It should replace an existing content type.")]
  public async Task Given_Exist_When_CreateOrReplace_Then_Replaced()
  {
    CreateOrReplaceContentTypePayload payload = new()
    {
      IsInvariant = true,
      UniqueName = "blog-entry",
      DisplayName = "Blog entry",
      Description = "Replaced description."
    };

    CreateOrReplaceContentTypeResult result = await _contentTypeService.CreateOrReplaceAsync(payload, _contentType.EntityId);
    Assert.False(result.Created);

    AssertContentType(result.ContentType, _contentType.EntityId, true, "blog-entry", "Blog entry", "Replaced description.");

    ContentType? persisted = await _contentTypeRepository.LoadAsync("blog-entry");
    Assert.NotNull(persisted);
    Assert.Equal(_contentType.EntityId, persisted.EntityId);
    Assert.True(persisted.IsInvariant);
    Assert.Null(await _contentTypeRepository.LoadAsync("blog-post"));
  }

  [Fact(DisplayName = "It should update an existing content type.")]
  public async Task Given_Exist_When_Update_Then_Updated()
  {
    UpdateContentTypePayload payload = new()
    {
      IsInvariant = true,
      UniqueName = "blog-post-updated",
      DisplayName = new Optional<string>(" Updated Blog Post "),
      Description = new Optional<string>("  Updated description.  ")
    };

    ContentTypeDto contentType = await _contentTypeService.UpdateAsync(_contentType.EntityId, payload);
    AssertContentType(contentType, _contentType.EntityId, true, "blog-post-updated", "Updated Blog Post", "Updated description.");

    ContentType? persisted = await _contentTypeRepository.LoadAsync(_contentType.Id);
    Assert.NotNull(persisted);
    Assert.True(persisted.IsInvariant);
    Assert.Equal("blog-post-updated", persisted.UniqueName.Value);
    Assert.Equal("Updated Blog Post", persisted.DisplayName?.Value);
    Assert.Equal("Updated description.", persisted.Description?.Value);
  }

  [Fact(DisplayName = "It should delete an existing content type.")]
  public async Task Given_Exist_When_Delete_Then_Deleted()
  {
    ContentTypeDto contentType = await _contentTypeService.DeleteAsync(_contentType.EntityId);
    Assert.Equal(_contentType.EntityId, contentType.Id);
    Assert.Equal("blog-post", contentType.UniqueName);

    Assert.Null(await _contentTypeService.ReadAsync(_contentType.EntityId));
    Assert.Null(await _contentTypeRepository.LoadAsync("blog-post"));
  }

  [Fact(DisplayName = "It should return the correct content type when found by id.")]
  public async Task Given_Id_When_Read_Then_Found()
  {
    ContentTypeDto? contentType = await _contentTypeService.ReadAsync(_contentType.EntityId);
    Assert.NotNull(contentType);
    AssertContentType(contentType, _contentType.EntityId, false, "blog-post", "Blog Post", "A blog post content type.");
  }

  [Fact(DisplayName = "It should return the correct content type when found by unique name.")]
  public async Task Given_UniqueName_When_Read_Then_Found()
  {
    ContentTypeDto? contentType = await _contentTypeService.ReadAsync(uniqueName: "BLOG-POST");
    Assert.NotNull(contentType);
    Assert.Equal(_contentType.EntityId, contentType.Id);
    Assert.Equal("blog-post", contentType.UniqueName);
  }

  [Fact(DisplayName = "It should return null when content type was not found.")]
  public async Task Given_NotExist_When_Read_Then_NullReturned()
  {
    Assert.Null(await _contentTypeService.ReadAsync(Guid.NewGuid()));
    Assert.Null(await _contentTypeService.ReadAsync(uniqueName: "missing"));
  }

  [Fact(DisplayName = "It should return the correct search results.")]
  public async Task Given_ContentTypes_When_Search_Then_CorrectResults()
  {
    ContentType page = CreateContentType("page", "Page", "A page.", isInvariant: true);
    ContentType product = CreateContentType("product", "Product", "A product.", isInvariant: false);
    ContentType category = CreateContentType("category", "Category", "A category.", isInvariant: true);
    await _contentTypeRepository.SaveAsync([page, product, category]);

    SearchContentTypesPayload payload = new()
    {
      Ids = [_contentType.EntityId, page.EntityId, product.EntityId, category.EntityId],
      Search = new TextSearch(["blog"], SearchMode.All),
      IsInvariant = false,
      Sort = [new SortOption<ContentTypeSort>(ContentTypeSort.UniqueName, SortDirection.Ascending)],
      Offset = 0,
      Limit = 10
    };
    SearchResults<ContentTypeDto> results = await _contentTypeService.SearchAsync(payload);
    Assert.Equal(1, results.Total);
    Assert.Equal(_contentType.EntityId, Assert.Single(results.Items).Id);

    payload = new()
    {
      Ids = [page.EntityId, product.EntityId, category.EntityId],
      IsInvariant = true,
      Sort = [new SortOption<ContentTypeSort>(ContentTypeSort.UniqueName, SortDirection.Ascending)],
      Offset = 1,
      Limit = 1
    };
    results = await _contentTypeService.SearchAsync(payload);
    Assert.Equal(2, results.Total);
    Assert.Equal(page.EntityId, Assert.Single(results.Items).Id);
  }

  [Fact(DisplayName = "It should return an empty search result when no content type matches.")]
  public async Task Given_NoMatch_When_Search_Then_EmptyResults()
  {
    SearchResults<ContentTypeDto> results = await _contentTypeService.SearchAsync(new SearchContentTypesPayload
    {
      Search = new TextSearch(["zzzz"], SearchMode.All),
      Limit = 10
    });
    Assert.Equal(0, results.Total);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException when creating a content type with a used unique name.")]
  public async Task Given_UniqueNameConflict_When_CreateOrReplace_Then_UniqueNameAlreadyUsedException()
  {
    CreateOrReplaceContentTypePayload payload = new("BLOG-POST");
    Guid id = Guid.NewGuid();

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _contentTypeService.CreateOrReplaceAsync(payload, id));
    AssertUniqueNameConflict(exception, id, _contentType.EntityId, "BLOG-POST");
  }

  [Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException when replacing a content type with a used unique name.")]
  public async Task Given_UniqueNameConflict_When_Replace_Then_UniqueNameAlreadyUsedException()
  {
    ContentType other = CreateContentType("other", "Other", "Other content type.", isInvariant: false);
    await _contentTypeRepository.SaveAsync(other);

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _contentTypeService.CreateOrReplaceAsync(new CreateOrReplaceContentTypePayload("BLOG-POST"), other.EntityId));
    AssertUniqueNameConflict(exception, other.EntityId, _contentType.EntityId, "BLOG-POST");
  }

  [Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException when updating a content type with a used unique name.")]
  public async Task Given_UniqueNameConflict_When_Update_Then_UniqueNameAlreadyUsedException()
  {
    ContentType other = CreateContentType("other", "Other", "Other content type.", isInvariant: true);
    await _contentTypeRepository.SaveAsync(other);

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _contentTypeService.UpdateAsync(other.EntityId, new UpdateContentTypePayload { UniqueName = "BLOG-POST" }));
    AssertUniqueNameConflict(exception, other.EntityId, _contentType.EntityId, "BLOG-POST");
  }

  [Fact(DisplayName = "It should throw TooManyResultsException when multiple content types were read.")]
  public async Task Given_MultipleResults_When_Read_Then_TooManyResultsException()
  {
    ContentType other = CreateContentType("other", "Other", "Other content type.", isInvariant: false);
    await _contentTypeRepository.SaveAsync(other);

    TooManyResultsException<ContentTypeDto> exception = await Assert.ThrowsAsync<TooManyResultsException<ContentTypeDto>>(
      () => _contentTypeService.ReadAsync(_contentType.EntityId, other.UniqueName.Value));
    Assert.Equal(1, exception.Data["ExpectedCount"]);
    Assert.Equal(2, exception.Data["ActualCount"]);
  }

  [Fact(DisplayName = "It should not return a content type from another realm.")]
  public async Task Given_OtherRealmContentType_When_Read_Then_NullReturned()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    ContentType foreign = await SaveContentTypeInRealmAsync(otherRealm, "foreign");

    Assert.Null(await _contentTypeService.ReadAsync(foreign.EntityId));
    Assert.Null(await _contentTypeService.ReadAsync(uniqueName: foreign.UniqueName.Value));

    SearchResults<ContentTypeDto> results = await _contentTypeService.SearchAsync(new SearchContentTypesPayload { Limit = 10 });
    Assert.DoesNotContain(results.Items, item => item.Id == foreign.EntityId);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when updating a content type from another realm.")]
  public async Task Given_OtherRealmContentType_When_Update_Then_EntityNotFoundException()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    ContentType foreign = await SaveContentTypeInRealmAsync(otherRealm, "foreign");

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _contentTypeService.UpdateAsync(foreign.EntityId, new UpdateContentTypePayload { DisplayName = new Optional<string>("Hijacked") }));

    await UseRealmAsync(otherRealm);
    ContentType? persisted = await _contentTypeRepository.LoadAsync(foreign.Id);
    Assert.NotNull(persisted);
    Assert.Equal("Foreign", persisted.DisplayName?.Value);
  }

  [Fact(DisplayName = "It should create a content type when the same unique name exists in another realm.")]
  public async Task Given_SameUniqueNameInOtherRealm_When_CreateOrReplace_Then_Created()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    await SaveContentTypeInRealmAsync(otherRealm, "shared");

    CreateOrReplaceContentTypeResult result = await _contentTypeService.CreateOrReplaceAsync(
      new CreateOrReplaceContentTypePayload("shared", isInvariant: true));
    Assert.True(result.Created);
    Assert.Equal("shared", result.ContentType.UniqueName);
    Assert.True(result.ContentType.IsInvariant);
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

  private void AssertContentType(
    ContentTypeDto contentType,
    Guid id,
    bool isInvariant,
    string uniqueName,
    string? displayName,
    string? description)
  {
    Assert.Equal(id, contentType.Id);
    Assert.Equal(isInvariant, contentType.IsInvariant);
    Assert.Equal(uniqueName, contentType.UniqueName);
    Assert.Equal(displayName, contentType.DisplayName);
    Assert.Equal(description, contentType.Description);
    Assert.Equal(Context.Realm?.Id.ToGuid(), contentType.Realm?.Id);
    AssertActor(contentType.CreatedBy);
    Assert.Equal(Context.Timestamp.ToUniversalTime(), contentType.CreatedOn, TimeSpan.FromSeconds(10));
  }

  private static void AssertActor(ActorDto actor)
  {
    Assert.Equal(ActorType.User, actor.Type);
    Assert.Equal("admin", actor.DisplayName);
  }

  private void AssertUniqueNameConflict(UniqueNameAlreadyUsedException exception, Guid entityId, Guid conflictId, string uniqueName)
  {
    Assert.Equal(Context.RealmId, exception.Data["RealmId"]);
    Assert.Equal(ContentType.EntityType, exception.Data["EntityType"]);
    Assert.Equal(entityId, exception.Data["EntityId"]);
    Assert.Equal(conflictId, exception.Data["ConflictId"]);
    Assert.Equal(uniqueName, exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(ContentType.UniqueName), exception.Data["PropertyName"]);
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
