using Krakenar.Builders;
using Krakenar.Contracts.Dashboard;
using Krakenar.Core;
using Krakenar.Core.Contents;
using Krakenar.Core.Dashboard;
using Krakenar.Core.Encryption;
using Krakenar.Core.Realms;
using Krakenar.Core.Sessions;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Dashboard;

[Trait(Traits.Category, Categories.Integration)]
public class DashboardIntegrationTests : IntegrationTests
{
  private readonly IContentRepository _contentRepository;
  private readonly IContentTypeRepository _contentTypeRepository;
  private readonly IDashboardService _dashboardService;
  private readonly IEncryptionManager _encryptionManager;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ISessionRepository _sessionRepository;
  private readonly ITokenManager _tokenManager;
  private readonly IUserRepository _userRepository;

  public DashboardIntegrationTests()
  {
    _contentRepository = ServiceProvider.GetRequiredService<IContentRepository>();
    _contentTypeRepository = ServiceProvider.GetRequiredService<IContentTypeRepository>();
    _dashboardService = ServiceProvider.GetRequiredService<IDashboardService>();
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _sessionRepository = ServiceProvider.GetRequiredService<ISessionRepository>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
    _userRepository = ServiceProvider.GetRequiredService<IUserRepository>();
  }

  [Fact(DisplayName = "It should return realm statistics and the most recently updated active sessions.")]
  public async Task Given_RealmContext_When_GetStatistics_Then_CountsAndActiveSessionsReturned()
  {
    User user = CreateUser("ada");
    await _userRepository.SaveAsync(user);

    DateTime start = Context.Timestamp.AddMinutes(-20);
    List<Session> sessions = [];
    for (int i = 0; i < 11; i++)
    {
      Session session = new SessionBuilder()
        .WithUser(user)
        .WithCreatedOn(start.AddMinutes(i))
        .WithParty(Context.Party)
        .WithCustomAttribute("IpAddress", $"203.0.113.{i}")
        .Build();
      sessions.Add(session);
    }
    await _sessionRepository.SaveAsync(sessions);

    Session inactive = sessions[10];
    inactive.SignOut(start.AddMinutes(30), Context.Party);
    await _sessionRepository.SaveAsync(inactive);

    ContentType contentType = new ContentTypeBuilder()
      .WithRealm(Context.Realm)
      .WithUniqueName("page")
      .WithIsInvariant()
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _contentTypeRepository.SaveAsync(contentType);
    Content content = new ContentBuilder()
      .WithContentType(contentType)
      .WithUniqueName("home")
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _contentRepository.SaveAsync(content);

    Realm originalRealm = Context.Realm!;
    Realm otherRealm = await CreateRealmAsync("other");
    await UseRealmAsync(otherRealm);
    User otherUser = CreateUser("grace");
    await _userRepository.SaveAsync(otherUser);
    Session otherSession = new SessionBuilder()
      .WithUser(otherUser)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _sessionRepository.SaveAsync(otherSession);
    await UseRealmAsync(originalRealm);

    StatisticsDto statistics = await _dashboardService.GetStatisticsAsync();

    Assert.Equal(2, statistics.RealmCount);
    Assert.Equal(1, statistics.UserCount);
    Assert.Equal(11, statistics.SessionCount);
    Assert.Equal(0, statistics.MessageCount);
    Assert.Equal(1, statistics.ContentCount);
    Assert.Equal(10, statistics.Sessions.Count);
    Assert.All(statistics.Sessions, session => Assert.True(session.IsActive));
    Assert.DoesNotContain(statistics.Sessions, session => session.Id == inactive.EntityId);
    Assert.Equal(
      sessions.Take(10).Reverse().Select(session => session.EntityId),
      statistics.Sessions.Select(session => session.Id));
    Assert.Equal("203.0.113.9", statistics.Sessions[0].CustomAttributes["IpAddress"]);
    Assert.Equal(user.EntityId, statistics.Sessions[0].User.Id);
  }

  [Fact(DisplayName = "It should count platform users and sessions when no realm is selected.")]
  public async Task Given_PlatformContext_When_GetStatistics_Then_PlatformCountsReturned()
  {
    User realmUser = CreateUser("ada");
    await _userRepository.SaveAsync(realmUser);
    Session realmSession = new SessionBuilder()
      .WithUser(realmUser)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _sessionRepository.SaveAsync(realmSession);

    Context.Realm = null;
    Context.RealmRowId = null;

    StatisticsDto statistics = await _dashboardService.GetStatisticsAsync();

    Assert.Equal(1, statistics.RealmCount);
    Assert.Equal(1, statistics.UserCount);
    Assert.Equal(0, statistics.SessionCount);
    Assert.Equal(0, statistics.MessageCount);
    Assert.Equal(0, statistics.ContentCount);
    Assert.Empty(statistics.Sessions);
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
