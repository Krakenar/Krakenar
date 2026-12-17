using Krakenar.Contracts;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Templates;
using Krakenar.Core;
using Krakenar.Core.Encryption;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;
using Krakenar.Core.Tokens;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Templates;

[Trait(Traits.Category, Categories.Integration)]
public class TemplateIntegrationTests : IntegrationTests
{
  private readonly IEncryptionManager _encryptionManager;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ITemplateRepository _templateRepository;
  private readonly ITemplateService _templateService;
  private readonly ITokenManager _tokenManager;

  private Template _template = null!;

  public TemplateIntegrationTests()
  {
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _templateRepository = ServiceProvider.GetRequiredService<ITemplateRepository>();
    _templateService = ServiceProvider.GetRequiredService<ITemplateService>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _template = CreateTemplate("welcome", "Welcome", "Welcome template.", "welcome", TemplateContent.Html("<p>Hello</p>"));
    await _templateRepository.SaveAsync(_template);
  }

  [Fact(DisplayName = "It should create a new template.")]
  public async Task Given_NotExist_When_CreateOrReplace_Then_Created()
  {
    CreateOrReplaceTemplatePayload payload = new()
    {
      UniqueName = "password-reset",
      DisplayName = " Password Reset ",
      Description = "  Reset the user password.  ",
      Subject = " Password Reset ",
      Content = new TemplateContentDto("TEXT/HTML", "  <p>Reset</p>  ")
    };

    Guid id = Guid.NewGuid();
    CreateOrReplaceTemplateResult result = await _templateService.CreateOrReplaceAsync(payload, id);
    Assert.True(result.Created);

    TemplateDto template = result.Template;
    AssertTemplate(template, id, "password-reset", "Password Reset", "Reset the user password.", "Password Reset", "text/html", "<p>Reset</p>");
    Assert.True(template.Version >= 1);

    Template? persisted = await _templateRepository.LoadAsync("password-reset");
    Assert.NotNull(persisted);
    Assert.Equal(id, persisted.EntityId);
    Assert.Equal("password-reset", persisted.UniqueName.Value);
    Assert.Equal("Password Reset", persisted.DisplayName?.Value);
    Assert.Equal("Reset the user password.", persisted.Description?.Value);
    Assert.Equal("Password Reset", persisted.Subject?.Value);
    Assert.Equal("text/html", persisted.Content.Type);
    Assert.Equal("<p>Reset</p>", persisted.Content.Text);
  }

  [Fact(DisplayName = "It should replace an existing template.")]
  public async Task Given_Exist_When_CreateOrReplace_Then_Replaced()
  {
    CreateOrReplaceTemplatePayload payload = new()
    {
      UniqueName = "welcome-email",
      DisplayName = "Welcome email",
      Description = "Welcome new users.",
      Subject = "Welcome",
      Content = new TemplateContentDto("text/plain", "Hello")
    };

    CreateOrReplaceTemplateResult result = await _templateService.CreateOrReplaceAsync(payload, _template.EntityId);
    Assert.False(result.Created);

    AssertTemplate(result.Template, _template.EntityId, "welcome-email", "Welcome email", "Welcome new users.", "Welcome", "text/plain", "Hello");

    Template? persisted = await _templateRepository.LoadAsync("welcome-email");
    Assert.NotNull(persisted);
    Assert.Equal(_template.EntityId, persisted.EntityId);
    Assert.Null(await _templateRepository.LoadAsync("welcome"));
  }

  [Fact(DisplayName = "It should update an existing template.")]
  public async Task Given_Exist_When_Update_Then_Updated()
  {
    UpdateTemplatePayload payload = new()
    {
      UniqueName = "welcome-updated",
      DisplayName = new Optional<string>(" Updated Welcome "),
      Description = new Optional<string>("  Updated description.  "),
      Subject = new Optional<string>(" Updated subject "),
      Content = new TemplateContentDto("TEXT/PLAIN", "  Updated body  ")
    };

    TemplateDto template = await _templateService.UpdateAsync(_template.EntityId, payload);
    AssertTemplate(template, _template.EntityId, "welcome-updated", "Updated Welcome", "Updated description.", "Updated subject", "text/plain", "Updated body");

    Template? persisted = await _templateRepository.LoadAsync(_template.Id);
    Assert.NotNull(persisted);
    Assert.Equal("welcome-updated", persisted.UniqueName.Value);
    Assert.Equal("Updated Welcome", persisted.DisplayName?.Value);
    Assert.Equal("Updated description.", persisted.Description?.Value);
    Assert.Equal("Updated subject", persisted.Subject?.Value);
    Assert.Equal("text/plain", persisted.Content.Type);
    Assert.Equal("Updated body", persisted.Content.Text);
  }

  [Fact(DisplayName = "It should delete an existing template.")]
  public async Task Given_Exist_When_Delete_Then_Deleted()
  {
    TemplateDto template = await _templateService.DeleteAsync(_template.EntityId);
    Assert.Equal(_template.EntityId, template.Id);
    Assert.Equal("welcome", template.UniqueName);

    Assert.Null(await _templateService.ReadAsync(_template.EntityId));
    Assert.Null(await _templateRepository.LoadAsync("welcome"));
  }

  [Fact(DisplayName = "It should return the correct template when found by id.")]
  public async Task Given_Id_When_Read_Then_Found()
  {
    TemplateDto? template = await _templateService.ReadAsync(_template.EntityId);
    Assert.NotNull(template);
    AssertTemplate(template, _template.EntityId, "welcome", "Welcome", "Welcome template.", "welcome", "text/html", "<p>Hello</p>");
  }

  [Fact(DisplayName = "It should return the correct template when found by unique name.")]
  public async Task Given_UniqueName_When_Read_Then_Found()
  {
    TemplateDto? template = await _templateService.ReadAsync(uniqueName: "WELCOME");
    Assert.NotNull(template);
    Assert.Equal(_template.EntityId, template.Id);
    Assert.Equal("welcome", template.UniqueName);
  }

  [Fact(DisplayName = "It should return null when template was not found.")]
  public async Task Given_NotExist_When_Read_Then_NullReturned()
  {
    Assert.Null(await _templateService.ReadAsync(Guid.NewGuid()));
    Assert.Null(await _templateService.ReadAsync(uniqueName: "missing"));
  }

  [Fact(DisplayName = "It should return the correct search results.")]
  public async Task Given_Templates_When_Search_Then_CorrectResults()
  {
    Template alpha = CreateTemplate("alpha", "Alpha", "First template.", "Alpha subject", TemplateContent.Html("<p>A</p>"));
    Template beta = CreateTemplate("beta", "Beta", "Second template.", "Beta subject", TemplateContent.PlainText("B"));
    Template gamma = CreateTemplate("gamma", "Gamma", "Third template.", "Gamma subject", TemplateContent.Html("<p>C</p>"));
    await _templateRepository.SaveAsync([alpha, beta, gamma]);

    SearchTemplatesPayload payload = new()
    {
      Ids = [_template.EntityId, alpha.EntityId, beta.EntityId, gamma.EntityId],
      Search = new TextSearch(["welcome"], SearchMode.All),
      ContentType = "TEXT/HTML",
      Sort = [new SortOption<TemplateSort>(TemplateSort.UniqueName, SortDirection.Ascending)],
      Offset = 0,
      Limit = 10
    };
    SearchResults<TemplateDto> results = await _templateService.SearchAsync(payload);
    Assert.Equal(1, results.Total);
    Assert.Equal(_template.EntityId, Assert.Single(results.Items).Id);

    payload = new()
    {
      Ids = [alpha.EntityId, beta.EntityId, gamma.EntityId],
      Sort = [new SortOption<TemplateSort>(TemplateSort.UniqueName, SortDirection.Ascending)],
      Offset = 1,
      Limit = 1
    };
    results = await _templateService.SearchAsync(payload);
    Assert.Equal(3, results.Total);
    Assert.Equal(beta.EntityId, Assert.Single(results.Items).Id);
  }

  [Fact(DisplayName = "It should return an empty search result when no template matches.")]
  public async Task Given_NoMatch_When_Search_Then_EmptyResults()
  {
    SearchResults<TemplateDto> results = await _templateService.SearchAsync(new SearchTemplatesPayload
    {
      Search = new TextSearch(["zzzz"], SearchMode.All),
      Limit = 10
    });
    Assert.Equal(0, results.Total);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException when creating a template with a used unique name.")]
  public async Task Given_UniqueNameConflict_When_CreateOrReplace_Then_UniqueNameAlreadyUsedException()
  {
    CreateOrReplaceTemplatePayload payload = new("WELCOME", new TemplateContentDto("text/html", "<p>Conflict</p>"));
    Guid id = Guid.NewGuid();

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _templateService.CreateOrReplaceAsync(payload, id));
    AssertUniqueNameConflict(exception, id, _template.EntityId, "WELCOME");
  }

  [Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException when replacing a template with a used unique name.")]
  public async Task Given_UniqueNameConflict_When_Replace_Then_UniqueNameAlreadyUsedException()
  {
    Template other = CreateTemplate("other", "Other", "Other template.", "Other", TemplateContent.Html("<p>Other</p>"));
    await _templateRepository.SaveAsync(other);

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _templateService.CreateOrReplaceAsync(new CreateOrReplaceTemplatePayload("WELCOME", new TemplateContentDto("text/html", "<p>Other</p>")), other.EntityId));
    AssertUniqueNameConflict(exception, other.EntityId, _template.EntityId, "WELCOME");
  }

  [Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException when updating a template with a used unique name.")]
  public async Task Given_UniqueNameConflict_When_Update_Then_UniqueNameAlreadyUsedException()
  {
    Template other = CreateTemplate("other", "Other", "Other template.", "Other", TemplateContent.Html("<p>Other</p>"));
    await _templateRepository.SaveAsync(other);

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _templateService.UpdateAsync(other.EntityId, new UpdateTemplatePayload { UniqueName = "WELCOME" }));
    AssertUniqueNameConflict(exception, other.EntityId, _template.EntityId, "WELCOME");
  }

  [Fact(DisplayName = "It should throw TooManyResultsException when multiple templates were read.")]
  public async Task Given_MultipleResults_When_Read_Then_TooManyResultsException()
  {
    Template other = CreateTemplate("other", "Other", "Other template.", "Other", TemplateContent.Html("<p>Other</p>"));
    await _templateRepository.SaveAsync(other);

    TooManyResultsException<TemplateDto> exception = await Assert.ThrowsAsync<TooManyResultsException<TemplateDto>>(
      () => _templateService.ReadAsync(_template.EntityId, other.UniqueName.Value));
    Assert.Equal(1, exception.Data["ExpectedCount"]);
    Assert.Equal(2, exception.Data["ActualCount"]);
  }

  [Fact(DisplayName = "It should not return a template from another realm.")]
  public async Task Given_OtherRealmTemplate_When_Read_Then_NullReturned()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    Template foreign = await SaveTemplateInRealmAsync(otherRealm, "foreign");

    Assert.Null(await _templateService.ReadAsync(foreign.EntityId));
    Assert.Null(await _templateService.ReadAsync(uniqueName: foreign.UniqueName.Value));

    SearchResults<TemplateDto> results = await _templateService.SearchAsync(new SearchTemplatesPayload { Limit = 10 });
    Assert.DoesNotContain(results.Items, item => item.Id == foreign.EntityId);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when updating a template from another realm.")]
  public async Task Given_OtherRealmTemplate_When_Update_Then_EntityNotFoundException()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    Template foreign = await SaveTemplateInRealmAsync(otherRealm, "foreign");

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _templateService.UpdateAsync(foreign.EntityId, new UpdateTemplatePayload { DisplayName = new Optional<string>("Hijacked") }));

    await UseRealmAsync(otherRealm);
    Template? persisted = await _templateRepository.LoadAsync(foreign.Id);
    Assert.NotNull(persisted);
    Assert.Equal("Foreign", persisted.DisplayName?.Value);
  }

  [Fact(DisplayName = "It should create a template when the same unique name exists in another realm.")]
  public async Task Given_SameUniqueNameInOtherRealm_When_CreateOrReplace_Then_Created()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    await SaveTemplateInRealmAsync(otherRealm, "shared");

    CreateOrReplaceTemplateResult result = await _templateService.CreateOrReplaceAsync(
      new CreateOrReplaceTemplatePayload("shared", new TemplateContentDto("text/html", "<p>Shared</p>")));
    Assert.True(result.Created);
    Assert.Equal("shared", result.Template.UniqueName);
  }

  private Template CreateTemplate(string uniqueName, string displayName, string description, string subject, TemplateContent content)
  {
    Template template = new(
      TemplateId.NewId(Context.RealmId),
      new UniqueName(Context.UniqueNameSettings, uniqueName),
      content,
      Context.Timestamp,
      Context.Party);
    template.Update(
      new Optional<DisplayName>(new DisplayName(displayName)),
      new Optional<Description>(new Description(description)),
      new Optional<TemplateSubject>(new TemplateSubject(subject)),
      content: null,
      Context.Timestamp,
      Context.Party);
    return template;
  }

  private void AssertTemplate(
    TemplateDto template,
    Guid id,
    string uniqueName,
    string? displayName,
    string? description,
    string? subject,
    string contentType,
    string contentText)
  {
    Assert.Equal(id, template.Id);
    Assert.Equal(uniqueName, template.UniqueName);
    Assert.Equal(displayName, template.DisplayName);
    Assert.Equal(description, template.Description);
    Assert.Equal(subject, template.Subject);
    Assert.Equal(contentType, template.Content.Type);
    Assert.Equal(contentText, template.Content.Text);
    Assert.Equal(Context.Realm?.Id.ToGuid(), template.Realm?.Id);
    AssertActor(template.CreatedBy);
    Assert.Equal(Context.Timestamp.ToUniversalTime(), template.CreatedOn, TimeSpan.FromSeconds(10));
  }

  private static void AssertActor(ActorDto actor)
  {
    Assert.Equal(ActorType.User, actor.Type);
    Assert.Equal("admin", actor.DisplayName);
  }

  private void AssertUniqueNameConflict(UniqueNameAlreadyUsedException exception, Guid entityId, Guid conflictId, string uniqueName)
  {
    Assert.Equal(Context.RealmId, exception.Data["RealmId"]);
    Assert.Equal(Template.EntityType, exception.Data["EntityType"]);
    Assert.Equal(entityId, exception.Data["EntityId"]);
    Assert.Equal(conflictId, exception.Data["ConflictId"]);
    Assert.Equal(uniqueName, exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(Template.UniqueName), exception.Data["PropertyName"]);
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

  private async Task<Template> SaveTemplateInRealmAsync(Realm realm, string uniqueName)
  {
    Realm original = Context.Realm!;
    await UseRealmAsync(realm);

    Template template = CreateTemplate(uniqueName, "Foreign", "Foreign template.", "Foreign", TemplateContent.Html("<p>Foreign</p>"));
    await _templateRepository.SaveAsync(template);

    await UseRealmAsync(original);
    return template;
  }

  private async Task UseRealmAsync(Realm realm)
  {
    Context.Realm = realm;
    ResolvedRealm? resolved = await _realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
  }
}
