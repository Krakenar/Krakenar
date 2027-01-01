using Krakenar.Builders;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Sessions;
using Krakenar.Core;
using Krakenar.Core.Encryption;
using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Sessions;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Sessions;

[Trait(Traits.Category, Categories.Integration)]
public class SessionIntegrationTests : IntegrationTests
{
  private const string Password = "P@s$W0rD";

  private readonly IEncryptionManager _encryptionManager;
  private readonly IPasswordManager _passwordManager;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ISessionRepository _sessionRepository;
  private readonly ISessionService _sessionService;
  private readonly ITokenManager _tokenManager;
  private readonly IUserRepository _userRepository;

  private User _user = null!;
  private Session _session = null!;

  public SessionIntegrationTests()
  {
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _passwordManager = ServiceProvider.GetRequiredService<IPasswordManager>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _sessionRepository = ServiceProvider.GetRequiredService<ISessionRepository>();
    _sessionService = ServiceProvider.GetRequiredService<ISessionService>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
    _userRepository = ServiceProvider.GetRequiredService<IUserRepository>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _user = CreateUser("ada", verified: true);
    _user.SetPassword(_passwordManager.ValidateAndHash(Password), Context.Timestamp, Context.Party);
    await _userRepository.SaveAsync(_user);

    _session = new SessionBuilder()
      .WithUser(_user)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _sessionRepository.SaveAsync(_session);
  }

  [Fact(DisplayName = "It should create a persistent session.")]
  public async Task Given_ConfirmedUser_When_Create_Then_Created()
  {
    SessionDto session = await _sessionService.CreateAsync(new CreateSessionPayload(_user.UniqueName.Value, isPersistent: true)
    {
      CustomAttributes = { ["device"] = "laptop" }
    });

    Assert.Equal(_user.EntityId, session.User.Id);
    Assert.True(session.IsPersistent);
    Assert.True(session.IsActive);
    Assert.False(string.IsNullOrWhiteSpace(session.RefreshToken));
    Assert.Equal("laptop", session.CustomAttributes["device"]);

    RefreshToken refreshToken = RefreshToken.Decode(session.RefreshToken!);
    Assert.Equal(session.Id, refreshToken.SessionId);

    SessionDto? read = await _sessionService.ReadAsync(session.Id);
    Assert.NotNull(read);
    Assert.Null(read.RefreshToken);

    Session? persisted = await _sessionRepository.LoadAsync(new SessionId(Context.RealmId, session.Id));
    Assert.NotNull(persisted);
    Assert.True(_passwordManager.Verify(refreshToken.Secret, persisted.SecretHash!));
  }

  [Fact(DisplayName = "It should sign in a confirmed user.")]
  public async Task Given_ConfirmedUser_When_SignIn_Then_SignedIn()
  {
    SessionDto session = await _sessionService.SignInAsync(new SignInSessionPayload("ada", Password, isPersistent: true));
    Assert.Equal(_user.EntityId, session.User.Id);
    Assert.True(session.IsActive);
    Assert.False(string.IsNullOrWhiteSpace(session.RefreshToken));
  }

  [Fact(DisplayName = "It should throw UserIsNotConfirmedException when signing in an unconfirmed user.")]
  public async Task Given_UnconfirmedUser_When_SignIn_Then_UserIsNotConfirmedException()
  {
    User pending = CreateUser("pending", verified: false);
    pending.SetPassword(_passwordManager.ValidateAndHash(Password), Context.Timestamp, Context.Party);
    await _userRepository.SaveAsync(pending);

    await Assert.ThrowsAsync<UserIsNotConfirmedException>(
      () => _sessionService.SignInAsync(new SignInSessionPayload("pending", Password)));
  }

  [Fact(DisplayName = "It should renew a persistent session and reject the previous refresh token.")]
  public async Task Given_PersistentSession_When_Renew_Then_RefreshTokenRotated()
  {
    SessionDto created = await _sessionService.CreateAsync(new CreateSessionPayload(_user.EntityId.ToString(), isPersistent: true));
    Assert.NotNull(created.RefreshToken);

    SessionDto renewed = await _sessionService.RenewAsync(new RenewSessionPayload(created.RefreshToken!)
    {
      CustomAttributes = { ["device"] = "phone" }
    });
    Assert.Equal(created.Id, renewed.Id);
    Assert.NotEqual(created.RefreshToken, renewed.RefreshToken);
    Assert.Equal("phone", renewed.CustomAttributes["device"]);

    IncorrectSessionSecretException exception = await Assert.ThrowsAsync<IncorrectSessionSecretException>(
      () => _sessionService.RenewAsync(new RenewSessionPayload(created.RefreshToken!)));
    Assert.Equal(created.Id, exception.Data["SessionId"]);

    SessionDto again = await _sessionService.RenewAsync(new RenewSessionPayload(renewed.RefreshToken!));
    Assert.Equal(created.Id, again.Id);
  }

  [Fact(DisplayName = "It should throw SessionIsNotActiveException when renewing a signed-out session.")]
  public async Task Given_SignedOutSession_When_Renew_Then_SessionIsNotActiveException()
  {
    SessionDto created = await _sessionService.CreateAsync(new CreateSessionPayload(_user.UniqueName.Value, isPersistent: true));
    await _sessionService.SignOutAsync(created.Id);

    SessionIsNotActiveException exception = await Assert.ThrowsAsync<SessionIsNotActiveException>(
      () => _sessionService.RenewAsync(new RenewSessionPayload(created.RefreshToken!)));
    Assert.Equal(created.Id, exception.Data["SessionId"]);
  }

  [Fact(DisplayName = "It should sign out an active session.")]
  public async Task Given_ActiveSession_When_SignOut_Then_Inactive()
  {
    SessionDto session = await _sessionService.SignOutAsync(_session.EntityId);
    Assert.Equal(_session.EntityId, session.Id);
    Assert.False(session.IsActive);
    Assert.Null(session.RefreshToken);
    Assert.NotNull(session.SignedOutOn);

    Session? persisted = await _sessionRepository.LoadAsync(_session.Id);
    Assert.NotNull(persisted);
    Assert.False(persisted.IsActive);
  }

  [Fact(DisplayName = "It should return the session found by identifier.")]
  public async Task Given_Session_When_Read_Then_Returned()
  {
    SessionDto? session = await _sessionService.ReadAsync(_session.EntityId);
    Assert.NotNull(session);
    Assert.Equal(_session.EntityId, session.Id);
    Assert.Equal(_user.EntityId, session.User.Id);
    Assert.True(session.IsActive);
    Assert.Null(session.RefreshToken);
  }

  [Fact(DisplayName = "It should return null when the session was not found.")]
  public async Task Given_Unknown_When_Read_Then_NullReturned()
  {
    Assert.Null(await _sessionService.ReadAsync(Guid.NewGuid()));
  }

  [Fact(DisplayName = "It should return the correct search results.")]
  public async Task Given_Sessions_When_Search_Then_CorrectResults()
  {
    Session older = new SessionBuilder()
      .WithUser(_user)
      .WithCreatedOn(Context.Timestamp.AddMinutes(-5))
      .WithParty(Context.Party)
      .Build();
    Session otherUserSession = await SaveSessionForUserAsync("grace");
    await _sessionRepository.SaveAsync(older);

    SearchResults<SessionDto> results = await _sessionService.SearchAsync(new SearchSessionsPayload
    {
      UserId = _user.EntityId,
      IsActive = true,
      IsPersistent = false,
      Search = new TextSearch(["ada"], SearchMode.All),
      Sort = [new SortOption<SessionSort>(SessionSort.CreatedOn, SortDirection.Descending)],
      Offset = 0,
      Limit = 1
    });
    Assert.Equal(2, results.Total);
    SessionDto found = Assert.Single(results.Items);
    Assert.Equal(_session.EntityId, found.Id);
    Assert.Null(found.RefreshToken);

    SearchResults<SessionDto> page = await _sessionService.SearchAsync(new SearchSessionsPayload
    {
      UserId = _user.EntityId,
      Sort = [new SortOption<SessionSort>(SessionSort.CreatedOn, SortDirection.Descending)],
      Offset = 1,
      Limit = 1
    });
    Assert.Equal(older.EntityId, Assert.Single(page.Items).Id);
    Assert.DoesNotContain(results.Items, item => item.Id == otherUserSession.EntityId);
  }

  [Fact(DisplayName = "It should return an empty search result when no session matches.")]
  public async Task Given_NoMatch_When_Search_Then_EmptyResults()
  {
    SearchResults<SessionDto> results = await _sessionService.SearchAsync(new SearchSessionsPayload
    {
      Search = new TextSearch(["zzzz"], SearchMode.All),
      Limit = 10
    });
    Assert.Equal(0, results.Total);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should not return a session from another realm.")]
  public async Task Given_OtherRealmSession_When_Read_Then_NullReturned()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    Session foreign = await SaveSessionInRealmAsync(otherRealm, "foreign");

    Assert.Null(await _sessionService.ReadAsync(foreign.EntityId));

    SearchResults<SessionDto> results = await _sessionService.SearchAsync(new SearchSessionsPayload { Limit = 10 });
    Assert.DoesNotContain(results.Items, item => item.Id == foreign.EntityId);
  }

  private User CreateUser(string uniqueName, bool verified)
  {
    return new UserBuilder()
      .WithRealm(Context.Realm)
      .WithUniqueName(uniqueName)
      .WithEmail(new EmailPayload($"{uniqueName}@example.com", verified))
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
  }

  private async Task<Session> SaveSessionForUserAsync(string uniqueName)
  {
    User user = CreateUser(uniqueName, verified: true);
    await _userRepository.SaveAsync(user);
    Session session = new SessionBuilder()
      .WithUser(user)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _sessionRepository.SaveAsync(session);
    return session;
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

  private async Task<Session> SaveSessionInRealmAsync(Realm realm, string uniqueName)
  {
    Realm original = Context.Realm!;
    await UseRealmAsync(realm);
    Session session = await SaveSessionForUserAsync(uniqueName);
    await UseRealmAsync(original);
    return session;
  }

  private async Task UseRealmAsync(Realm realm)
  {
    Context.Realm = realm;
    ResolvedRealm? resolved = await _realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
  }
}
