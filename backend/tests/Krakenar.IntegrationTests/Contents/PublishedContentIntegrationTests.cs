using Krakenar.Builders;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.Core.Contents.Queries;
using Krakenar.Core.Encryption;
using Krakenar.Core.Localization;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.EntityFrameworkCore;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.EntityFrameworkCore.PostgreSQL;
using Krakenar.Infrastructure;
using Logitar;
using Logitar.CQRS;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Contents;

[Trait(Traits.Category, Categories.Integration)]
public class PublishedContentIntegrationTests : IntegrationTests
{
  private readonly KrakenarContext _database;
  private readonly IContentService _contentService;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IEncryptionManager _encryptionManager;
  private readonly ILanguageRepository _languageRepository;
  private readonly IPublishedContentService _publishedContentService;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ITokenManager _tokenManager;

  private ContentType _articleType = null!;
  private ContentType _pageType = null!;
  private Language _english = null!;
  private Language _french = null!;

  public PublishedContentIntegrationTests()
  {
    _database = ServiceProvider.GetRequiredService<KrakenarContext>();
    _contentService = ServiceProvider.GetRequiredService<IContentService>();
    _contentTypeRepository = ServiceProvider.GetRequiredService<IContentTypeRepository>();
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _languageRepository = ServiceProvider.GetRequiredService<ILanguageRepository>();
    _publishedContentService = ServiceProvider.GetRequiredService<IPublishedContentService>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
  }

  protected override IServiceProvider BuildServiceProvider()
  {
    string? connectionString = EnvironmentHelper.TryGetString("POSTGRESQLCONNSTR_Krakenar")
      ?? Configuration.GetConnectionString("PostgreSQL")
      ?? throw new InvalidOperationException("The PostgreSQL connection string was not found.");

    ServiceCollection services = new();
    services.AddSingleton(Configuration);
    services.AddKrakenarCore();
    services.AddKrakenarInfrastructure();
    services.AddKrakenarEntityFrameworkCore();
    services.AddKrakenarEntityFrameworkCorePostgreSQL(connectionString.Replace("{Database}", GetType().Name));
    services.AddSingleton<IApplicationContext>(Context);
    RegisterPublishedContent(services);
    return services.BuildServiceProvider();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _english = CreateLanguage("en", isDefault: true);
    _french = CreateLanguage("fr");
    await _languageRepository.SaveAsync([_english, _french]);

    _articleType = CreateContentType("article", isInvariant: false);
    _pageType = CreateContentType("page", isInvariant: true);
    await _contentTypeRepository.SaveAsync([_articleType, _pageType]);
  }

  [Fact(DisplayName = "It should return the published invariant content.")]
  public async Task Given_PublishedInvariant_When_Read_Then_PublishedContentReturned()
  {
    ContentDto created = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "about")
    {
      DisplayName = " About ",
      Description = "  The about page.  "
    })).Content;
    ContentDto published = await _contentService.PublishAsync(created.Id);

    PublishedContentDto? content = await _publishedContentService.ReadAsync(published.Id);

    Assert.NotNull(content);
    Assert.Equal(published.Id, content.Id);
    Assert.Empty(content.Locales);
    AssertPublishedLocale(content.Invariant, "about", "About", "The about page.", published.Version);
    PublishedContentEntity persisted = Assert.Single(await LoadPublishedContentsAsync(published.Id));
    Assert.Null(persisted.LanguageId);
    Assert.Equal("about", persisted.UniqueName);
    Assert.Equal(published.Version, persisted.Version);
  }

  [Fact(DisplayName = "It should return the published invariant and locales.")]
  public async Task Given_PublishedLocales_When_Read_Then_InvariantAndLocalesReturned()
  {
    ContentDto created = await CreateArticleAsync("clean-architecture", "The Clean Architecture", "An article.");
    await _contentService.SaveLocaleAsync(created.Id, _french.Locale.Code, new SaveContentLocalePayload("architecture-propre")
    {
      DisplayName = "Architecture propre",
      Description = "Un article."
    });
    ContentDto published = await _contentService.PublishAsync(created.Id);

    PublishedContentDto? content = await _publishedContentService.ReadAsync(published.Id);

    Assert.NotNull(content);
    Assert.Equal(published.Id, content.Id);
    Assert.NotNull(content.Invariant);
    Assert.Equal("clean-architecture", content.Invariant.UniqueName);
    Assert.Equal("The Clean Architecture", content.Invariant.DisplayName);
    Assert.Equal("An article.", content.Invariant.Description);
    Assert.Equal(2, content.Locales.Count);
    Assert.Contains(content.Locales, locale => locale.UniqueName == "clean-architecture" && locale.DisplayName == "The Clean Architecture");
    Assert.Contains(content.Locales, locale => locale.UniqueName == "architecture-propre" && locale.DisplayName == "Architecture propre" && locale.Description == "Un article.");

    PublishedContentEntity[] persisted = await LoadPublishedContentsAsync(published.Id);
    Assert.Equal(3, persisted.Length);
    AssertPublishedLocale(content.Invariant, persisted.Single(x => x.LanguageId is null));
    foreach (PublishedContentLocaleDto locale in content.Locales)
    {
      PublishedContentEntity row = Assert.Single(persisted, x => x.LanguageId is not null && x.UniqueName == locale.UniqueName);
      AssertPublishedLocale(locale, row);
    }
  }

  [Fact(DisplayName = "It should return only the published locale when the invariant is unpublished.")]
  public async Task Given_PublishedLocale_When_Read_Then_NullInvariantReturned()
  {
    ContentDto created = await CreateArticleAsync("hexagonal", "Hexagonal", "Ports and adapters.");
    ContentDto published = await _contentService.PublishAsync(created.Id, _english.Locale.Code);

    PublishedContentDto? content = await _publishedContentService.ReadAsync(published.Id);

    Assert.NotNull(content);
    Assert.Equal(published.Id, content.Id);
    Assert.Null(content.Invariant);
    PublishedContentLocaleDto locale = Assert.Single(content.Locales);
    PublishedContentEntity persisted = Assert.Single(await LoadPublishedContentsAsync(published.Id));
    Assert.NotNull(persisted.LanguageId);
    AssertPublishedLocale(locale, persisted);
    Assert.Equal("hexagonal", locale.UniqueName);
    Assert.Equal("Hexagonal", locale.DisplayName);
    Assert.Equal("Ports and adapters.", locale.Description);
  }

  [Fact(DisplayName = "It should return null when the content is still a draft.")]
  public async Task Given_Draft_When_Read_Then_NullReturned()
  {
    ContentDto draft = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "draft"))).Content;

    Assert.Null(await _publishedContentService.ReadAsync(draft.Id));
    Assert.Empty(await LoadPublishedContentsAsync(draft.Id));
  }

  [Fact(DisplayName = "It should return null when the published content does not exist.")]
  public async Task Given_NotExist_When_Read_Then_NullReturned()
  {
    Assert.Null(await _publishedContentService.ReadAsync(Guid.NewGuid()));
  }

  [Fact(DisplayName = "It should keep the published snapshot after the draft is edited.")]
  public async Task Given_EditedPublishedContent_When_Read_Then_PublishedSnapshotReturned()
  {
    ContentDto created = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "about")
    {
      DisplayName = "About",
      Description = "The about page."
    })).Content;
    ContentDto published = await _contentService.PublishAsync(created.Id);
    await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "about-us")
    {
      DisplayName = "About Us",
      Description = "Updated."
    }, published.Id);

    PublishedContentDto? content = await _publishedContentService.ReadAsync(published.Id);

    Assert.NotNull(content);
    AssertPublishedLocale(content.Invariant, "about", "About", "The about page.", published.Version);
    Assert.Equal("about", Assert.Single(await LoadPublishedContentsAsync(published.Id)).UniqueName);
  }

  [Fact(DisplayName = "It should return null after the content is unpublished.")]
  public async Task Given_UnpublishedContent_When_Read_Then_NullReturned()
  {
    ContentDto created = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "jobs"))).Content;
    ContentDto published = await _contentService.PublishAsync(created.Id);
    await _contentService.UnpublishAsync(published.Id);

    Assert.Null(await _publishedContentService.ReadAsync(published.Id));
    Assert.Empty(await LoadPublishedContentsAsync(published.Id));
  }

  [Fact(DisplayName = "It should return null after the published content is deleted.")]
  public async Task Given_DeletedContent_When_Read_Then_NullReturned()
  {
    ContentDto created = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "gone"))).Content;
    ContentDto published = await _contentService.PublishAsync(created.Id);
    await _contentService.DeleteAsync(published.Id);

    Assert.Null(await _publishedContentService.ReadAsync(published.Id));
    Assert.Empty(await LoadPublishedContentsAsync(published.Id));
  }

  [Fact(DisplayName = "It should ignore published content from another realm.")]
  public async Task Given_OtherRealmContent_When_Read_Then_NullReturned()
  {
    ContentDto created = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "local"))).Content;
    ContentDto published = await _contentService.PublishAsync(created.Id);

    Realm original = Context.Realm!;
    Realm otherRealm = await CreateRealmAsync("other");
    await UseRealmAsync(otherRealm);
    ContentType foreignType = CreateContentType("foreign-page", isInvariant: true);
    await _contentTypeRepository.SaveAsync(foreignType);
    ContentDto foreign = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(foreignType.UniqueName.Value, "foreign"))).Content;
    ContentDto foreignPublished = await _contentService.PublishAsync(foreign.Id);

    PublishedContentDto? hidden = await _publishedContentService.ReadAsync(published.Id);
    PublishedContentDto? visible = await _publishedContentService.ReadAsync(foreignPublished.Id);
    await UseRealmAsync(original);
    PublishedContentDto? restored = await _publishedContentService.ReadAsync(published.Id);

    Assert.Null(hidden);
    Assert.NotNull(visible);
    Assert.Equal(foreignPublished.Id, visible.Id);
    Assert.NotNull(restored);
    Assert.Equal(published.Id, restored.Id);
    Assert.Equal("local", restored.Invariant?.UniqueName);
  }

  [Fact(DisplayName = "It should return null when no realm is selected.")]
  public async Task Given_PlatformContext_When_Read_Then_NullReturned()
  {
    ContentDto created = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_pageType.UniqueName.Value, "platform"))).Content;
    ContentDto published = await _contentService.PublishAsync(created.Id);
    Context.Realm = null;
    Context.RealmRowId = null;

    Assert.Null(await _publishedContentService.ReadAsync(published.Id));
  }

  private async Task<ContentDto> CreateArticleAsync(string uniqueName, string displayName, string description)
  {
    ContentDto content = (await _contentService.CreateOrReplaceAsync(new CreateOrReplaceContentPayload(_articleType.UniqueName.Value, uniqueName)
    {
      DisplayName = displayName,
      Description = description
    })).Content;
    return await _contentService.SaveLocaleAsync(content.Id, _english.Locale.Code, new SaveContentLocalePayload(uniqueName)
    {
      DisplayName = displayName,
      Description = description
    });
  }

  private ContentType CreateContentType(string uniqueName, bool isInvariant)
  {
    return new ContentTypeBuilder()
      .WithRealm(Context.Realm!)
      .WithUniqueName(uniqueName)
      .WithIsInvariant(isInvariant)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
  }

  private Language CreateLanguage(string locale, bool isDefault = false)
  {
    return new Language(LanguageId.NewId(Context.RealmId), new Locale(locale), isDefault, Context.Timestamp, Context.Party);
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

  private async Task UseRealmAsync(Realm realm)
  {
    Context.Realm = realm;
    ResolvedRealm? resolved = await _realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
  }

  private async Task<PublishedContentEntity[]> LoadPublishedContentsAsync(Guid contentId)
  {
    return await _database.PublishedContents.AsNoTracking()
      .Include(x => x.Content)
      .Include(x => x.Language)
      .Where(x => x.Content!.Id == contentId)
      .ToArrayAsync();
  }

  private static void AssertPublishedLocale(PublishedContentLocaleDto? locale, string uniqueName, string? displayName, string? description, long version)
  {
    Assert.NotNull(locale);
    Assert.Equal(uniqueName, locale.UniqueName);
    Assert.Equal(displayName, locale.DisplayName);
    Assert.Equal(description, locale.Description);
    Assert.Equal(version, locale.Version);
    Assert.Equal(ActorType.User, locale.PublishedBy.Type);
    Assert.Equal("admin", locale.PublishedBy.DisplayName);
    Assert.Equal(DateTime.UtcNow, locale.PublishedOn, TimeSpan.FromSeconds(10));
  }

  private static void AssertPublishedLocale(PublishedContentLocaleDto locale, PublishedContentEntity persisted)
  {
    Assert.Equal(persisted.UniqueName, locale.UniqueName);
    Assert.Equal(persisted.DisplayName, locale.DisplayName);
    Assert.Equal(persisted.Description, locale.Description);
    Assert.Equal(persisted.Version, locale.Version);
    Assert.Equal(ActorType.User, locale.PublishedBy.Type);
    Assert.Equal("admin", locale.PublishedBy.DisplayName);
    Assert.Equal(DateTime.UtcNow, locale.PublishedOn, TimeSpan.FromSeconds(10));
  }

  private static void RegisterPublishedContent(IServiceCollection services)
  {
    PublishedContentService.Register(services);

    Type handlerType = typeof(PublishedContentService).Assembly.GetType(
      "Krakenar.Core.Contents.Queries.ReadPublishedContentQueryHandler",
      throwOnError: true)!;
    services.AddTransient(typeof(IQueryHandler<ReadPublishedContentQuery, PublishedContentDto?>), handlerType);
  }
}
