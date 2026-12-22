using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Dashboard;
using Krakenar.Contracts.Sessions;
using Krakenar.Core;
using Krakenar.Core.Contacts;
using Krakenar.Core.Contents;
using Krakenar.Core.Dashboard;
using Krakenar.Core.Encryption;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages;
using Krakenar.Core.Realms;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using Krakenar.Core.Sessions;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Dashboard;

[Trait(Traits.Category, Categories.Integration)]
public class DashboardIntegrationTests : IntegrationTests
{
  private const string SendGridSecret = "SG.secret";

  private readonly IContentRepository _contentRepository;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IDashboardService _dashboardService;
  private readonly IEncryptionManager _encryptionManager;
  private readonly IMessageRepository _messageRepository;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ISenderRepository _senderRepository;
  private readonly ISessionRepository _sessionRepository;
  private readonly ITemplateRepository _templateRepository;
  private readonly ITokenManager _tokenManager;
  private readonly IUserRepository _userRepository;

  public DashboardIntegrationTests()
  {
    _contentRepository = ServiceProvider.GetRequiredService<IContentRepository>();
    _contentTypeRepository = ServiceProvider.GetRequiredService<IContentTypeRepository>();
    _dashboardService = ServiceProvider.GetRequiredService<IDashboardService>();
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _messageRepository = ServiceProvider.GetRequiredService<IMessageRepository>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _senderRepository = ServiceProvider.GetRequiredService<ISenderRepository>();
    _sessionRepository = ServiceProvider.GetRequiredService<ISessionRepository>();
    _templateRepository = ServiceProvider.GetRequiredService<ITemplateRepository>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
    _userRepository = ServiceProvider.GetRequiredService<IUserRepository>();
  }

  [Fact(DisplayName = "It should return empty realm statistics after initialization.")]
  public async Task Given_InitializedRealm_When_GetStatistics_Then_EmptyCountsReturned()
  {
    StatisticsDto statistics = await _dashboardService.GetStatisticsAsync();

    Assert.Equal(1, statistics.RealmCount);
    Assert.Equal(0, statistics.UserCount);
    Assert.Equal(0, statistics.SessionCount);
    Assert.Equal(0, statistics.MessageCount);
    Assert.Equal(0, statistics.ContentCount);
    Assert.Empty(statistics.Sessions);
  }

  [Fact(DisplayName = "It should count users, sessions, messages and contents in the current realm.")]
  public async Task Given_RealmData_When_GetStatistics_Then_CountsReturned()
  {
    User user = CreateUser("ada");
    await _userRepository.SaveAsync(user);
    Session session = await SaveSessionAsync(user, Context.Timestamp, "203.0.113.10");
    Content content = await SaveContentAsync("home");
    Message message = await SaveMessageAsync();

    StatisticsDto statistics = await _dashboardService.GetStatisticsAsync(new RequestOptions());

    Assert.Equal(1, statistics.RealmCount);
    Assert.Equal(1, statistics.UserCount);
    Assert.Equal(1, statistics.SessionCount);
    Assert.Equal(1, statistics.MessageCount);
    Assert.Equal(1, statistics.ContentCount);

    SessionDto dto = Assert.Single(statistics.Sessions);
    Assert.Equal(session.EntityId, dto.Id);
    Assert.Equal(user.EntityId, dto.User.Id);
    Assert.Equal(user.UniqueName.Value, dto.User.UniqueName);
    Assert.Equal(Context.Realm?.Id.ToGuid(), dto.User.Realm?.Id);
    Assert.True(dto.IsActive);
    Assert.False(dto.IsPersistent);
    Assert.Equal("203.0.113.10", dto.CustomAttributes["IpAddress"]);
    AssertActor(dto.CreatedBy);
    Assert.Equal(session.CreatedOn.ToUniversalTime(), dto.CreatedOn, TimeSpan.FromSeconds(10));

    Session? persisted = await _sessionRepository.LoadAsync(session.Id);
    Assert.NotNull(persisted);
    Assert.True(persisted.IsActive);
    Assert.NotNull(await _contentRepository.LoadAsync(content.Id));
    Assert.NotNull(await _messageRepository.LoadAsync(message.Id));
  }

  [Fact(DisplayName = "It should return the ten most recently updated active sessions.")]
  public async Task Given_ElevenActiveSessions_When_GetStatistics_Then_TenMostRecentReturned()
  {
    User user = CreateUser("ada");
    await _userRepository.SaveAsync(user);

    DateTime start = Context.Timestamp.AddMinutes(-20);
    List<Session> sessions = [];
    for (int i = 0; i < 11; i++)
    {
      sessions.Add(await SaveSessionAsync(user, start.AddMinutes(i), $"203.0.113.{i}"));
    }

    StatisticsDto statistics = await _dashboardService.GetStatisticsAsync();

    Assert.Equal(11, statistics.SessionCount);
    Assert.Equal(10, statistics.Sessions.Count);
    Assert.Equal(
      sessions.Skip(1).Reverse().Select(session => session.EntityId),
      statistics.Sessions.Select(session => session.Id));
    Assert.Equal("203.0.113.10", statistics.Sessions[0].CustomAttributes["IpAddress"]);
    Assert.DoesNotContain(statistics.Sessions, session => session.Id == sessions[0].EntityId);
  }

  [Fact(DisplayName = "It should return every active session when fewer than ten exist.")]
  public async Task Given_NineActiveSessions_When_GetStatistics_Then_AllReturned()
  {
    User user = CreateUser("ada");
    await _userRepository.SaveAsync(user);

    DateTime start = Context.Timestamp.AddMinutes(-10);
    List<Session> sessions = [];
    for (int i = 0; i < 9; i++)
    {
      sessions.Add(await SaveSessionAsync(user, start.AddMinutes(i), $"198.51.100.{i}"));
    }

    StatisticsDto statistics = await _dashboardService.GetStatisticsAsync();

    Assert.Equal(9, statistics.SessionCount);
    Assert.Equal(9, statistics.Sessions.Count);
    Assert.Equal(
      sessions.AsEnumerable().Reverse().Select(session => session.EntityId),
      statistics.Sessions.Select(session => session.Id));
  }

  [Fact(DisplayName = "It should exclude signed-out sessions from the active list.")]
  public async Task Given_SignedOutSession_When_GetStatistics_Then_InactiveExcludedFromList()
  {
    User user = CreateUser("ada");
    await _userRepository.SaveAsync(user);

    Session active = await SaveSessionAsync(user, Context.Timestamp.AddMinutes(-2), "203.0.113.1");
    Session inactive = await SaveSessionAsync(user, Context.Timestamp.AddMinutes(-1), "203.0.113.2");
    inactive.SignOut(Context.Timestamp, Context.Party);
    await _sessionRepository.SaveAsync(inactive);

    StatisticsDto statistics = await _dashboardService.GetStatisticsAsync();

    Assert.Equal(2, statistics.SessionCount);
    SessionDto dto = Assert.Single(statistics.Sessions);
    Assert.Equal(active.EntityId, dto.Id);
    Assert.True(dto.IsActive);

    Session? persisted = await _sessionRepository.LoadAsync(inactive.Id);
    Assert.NotNull(persisted);
    Assert.False(persisted.IsActive);
  }

  [Fact(DisplayName = "It should ignore users, sessions, messages and contents from another realm.")]
  public async Task Given_OtherRealmData_When_GetStatistics_Then_Isolated()
  {
    User user = CreateUser("ada");
    await _userRepository.SaveAsync(user);
    await SaveSessionAsync(user, Context.Timestamp, "203.0.113.20");
    await SaveContentAsync("home");
    await SaveMessageAsync();

    Realm originalRealm = Context.Realm!;
    Realm otherRealm = await CreateRealmAsync("other");
    await UseRealmAsync(otherRealm);
    User otherUser = CreateUser("grace");
    await _userRepository.SaveAsync(otherUser);
    await SaveSessionAsync(otherUser, Context.Timestamp, "203.0.113.21");
    await SaveContentAsync("foreign");
    await SaveMessageAsync();
    await UseRealmAsync(originalRealm);

    StatisticsDto statistics = await _dashboardService.GetStatisticsAsync();

    Assert.Equal(2, statistics.RealmCount);
    Assert.Equal(1, statistics.UserCount);
    Assert.Equal(1, statistics.SessionCount);
    Assert.Equal(1, statistics.MessageCount);
    Assert.Equal(1, statistics.ContentCount);
    SessionDto session = Assert.Single(statistics.Sessions);
    Assert.Equal(user.EntityId, session.User.Id);
    Assert.Equal("203.0.113.20", session.CustomAttributes["IpAddress"]);
  }

  [Fact(DisplayName = "It should count platform users and sessions when no realm is selected.")]
  public async Task Given_PlatformContext_When_GetStatistics_Then_PlatformCountsReturned()
  {
    User realmUser = CreateUser("ada");
    await _userRepository.SaveAsync(realmUser);
    await SaveSessionAsync(realmUser, Context.Timestamp, "203.0.113.30");
    await SaveContentAsync("home");
    await SaveMessageAsync();

    Context.Realm = null;
    Context.RealmRowId = null;

    User? admin = await _userRepository.LoadAsync("admin");
    Assert.NotNull(admin);
    Session platformSession = await SaveSessionAsync(admin, Context.Timestamp, "198.51.100.10");

    StatisticsDto statistics = await _dashboardService.GetStatisticsAsync();

    Assert.Equal(1, statistics.RealmCount);
    Assert.Equal(1, statistics.UserCount);
    Assert.Equal(1, statistics.SessionCount);
    Assert.Equal(0, statistics.MessageCount);
    Assert.Equal(0, statistics.ContentCount);

    SessionDto dto = Assert.Single(statistics.Sessions);
    Assert.Equal(platformSession.EntityId, dto.Id);
    Assert.Equal(admin.EntityId, dto.User.Id);
    Assert.Null(dto.User.Realm);
    Assert.Equal("198.51.100.10", dto.CustomAttributes["IpAddress"]);
  }

  private User CreateUser(string uniqueName)
  {
    return new UserBuilder()
      .WithRealm(Context.Realm)
      .WithUniqueName(uniqueName)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
  }

  private async Task<Session> SaveSessionAsync(User user, DateTime createdOn, string ipAddress)
  {
    Session session = new SessionBuilder()
      .WithUser(user)
      .WithCreatedOn(createdOn)
      .WithParty(Context.Party)
      .WithCustomAttribute("IpAddress", ipAddress)
      .Build();
    await _sessionRepository.SaveAsync(session);
    return session;
  }

  private async Task<Content> SaveContentAsync(string uniqueName)
  {
    ContentType contentType = new ContentTypeBuilder()
      .WithRealm(Context.Realm)
      .WithUniqueName($"{uniqueName}-type")
      .WithIsInvariant()
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _contentTypeRepository.SaveAsync(contentType);

    Content content = new ContentBuilder()
      .WithContentType(contentType)
      .WithUniqueName(uniqueName)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _contentRepository.SaveAsync(content);
    return content;
  }

  private async Task<Message> SaveMessageAsync()
  {
    Sender sender = new(
      SenderId.NewId(Context.RealmId),
      new Email("noreply@example.com"),
      new SendGridSettings(_encryptionManager.Encrypt(SendGridSecret)),
      isDefault: true,
      Context.Timestamp,
      Context.Party);
    await _senderRepository.SaveAsync(sender);

    Template template = new(
      TemplateId.NewId(Context.RealmId),
      new UniqueName(Context.UniqueNameSettings, "welcome"),
      TemplateContent.PlainText("Hello"),
      Context.Timestamp,
      Context.Party);
    await _templateRepository.SaveAsync(template);

    Message message = new(
      MessageId.NewId(Context.RealmId),
      sender,
      [new Recipient(email: new Email("ada@example.com"))],
      template,
      new Locale("en"),
      TemplateContent.PlainText("Hello"),
      createdOn: Context.Timestamp,
      party: Context.Party);
    await _messageRepository.SaveAsync(message);
    return message;
  }

  private static void AssertActor(ActorDto actor)
  {
    Assert.Equal(ActorType.User, actor.Type);
    Assert.Equal("admin", actor.DisplayName);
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
}
