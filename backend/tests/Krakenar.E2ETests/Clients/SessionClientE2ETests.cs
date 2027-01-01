using Bogus;
using Krakenar.Client.Sessions;
using Krakenar.Client.Users;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Sessions;
using Krakenar.Contracts.Users;

namespace Krakenar.Clients;

[Trait(Traits.Category, Categories.EndToEnd)]
public class SessionClientE2ETests : E2ETests
{
  private const string PasswordString = "P@s$W0rD";

  private readonly Faker _faker = new();

  public SessionClientE2ETests() : base()
  {
  }

  [Fact(DisplayName = "Sessions should be managed correctly through the API client.")]
  public async Task Given_Realm_When_Client_Then_Success()
  {
    await InitializeRealmAsync();

    KrakenarSettings.Realm = Realm.UniqueSlug;
    using HttpClient sessionClient = new();
    SessionClient sessions = new(sessionClient, KrakenarSettings);
    using HttpClient userClient = new();
    UserClient users = new(userClient, KrakenarSettings);

    Guid id = Guid.Parse("ff9543de-0651-4813-9bda-3ff69bfe3049");
    CreateOrReplaceUserPayload createOrReplaceUser = new("session_admin")
    {
      Email = new EmailPayload(_faker.Person.Email, isVerified: true)
    };
    CreateOrReplaceUserResult userResult = await users.CreateOrReplaceAsync(createOrReplaceUser, id, RequestOptions);
    Assert.NotNull(userResult.User);
    UserDto user = userResult.User;
    _ = await users.EnableAsync(user.Id, RequestOptions);
    user = await users.ResetPasswordAsync(user.Id, new ResetUserPasswordPayload(PasswordString), RequestOptions);

    SignInSessionPayload signInSession = new(user.UniqueName, PasswordString, isPersistent: true);
    signInSession.CustomAttributes["IpAddress"] = _faker.Internet.Ip();
    SessionDto session = await sessions.SignInAsync(signInSession, RequestOptions);
    Assert.Equal(user, session.User);
    Assert.True(session.IsPersistent);
    Assert.NotNull(session.RefreshToken);
    Assert.True(session.IsActive);
    Assert.Equal(signInSession.CustomAttributes.Count, session.CustomAttributes.Count);
    foreach (KeyValuePair<string, string> customAttribute in signInSession.CustomAttributes)
    {
      Assert.Equal(customAttribute.Value, session.CustomAttributes[customAttribute.Key]);
    }

    SessionDto? read = await sessions.ReadAsync(session.Id, RequestOptions);
    Assert.NotNull(read);
    Assert.Null(read.RefreshToken);

    RenewSessionPayload renewSession = new(session.RefreshToken);
    renewSession.CustomAttributes["AdditionalInformation"] = $@"{{""User-Agent"":""{_faker.Internet.UserAgent()}""}}";
    session = await sessions.RenewAsync(renewSession, RequestOptions);
    Assert.True(session.IsPersistent);
    Assert.NotNull(session.RefreshToken);
    Assert.True(session.IsActive);
    Assert.Equal(2, session.CustomAttributes.Count);
    Assert.Equal(signInSession.CustomAttributes["IpAddress"], session.CustomAttributes["IpAddress"]);
    Assert.Equal(renewSession.CustomAttributes["AdditionalInformation"], session.CustomAttributes["AdditionalInformation"]);

    string otherUniqueName = $"user_{Guid.NewGuid():N}";
    createOrReplaceUser = new(otherUniqueName)
    {
      Email = new EmailPayload($"{otherUniqueName}@example.com", isVerified: true)
    };
    userResult = await users.CreateOrReplaceAsync(createOrReplaceUser, id: null, RequestOptions);
    Assert.NotNull(userResult.User);
    UserDto otherUser = userResult.User;
    _ = await users.EnableAsync(otherUser.Id, RequestOptions);

    CreateSessionPayload createSession = new(otherUser.Id.ToString());
    SessionDto otherSession = await sessions.CreateAsync(createSession, RequestOptions);
    Assert.Equal(otherUser, otherSession.User);
    Assert.False(otherSession.IsPersistent);
    Assert.Null(otherSession.RefreshToken);
    Assert.True(otherSession.IsActive);
    Assert.Empty(otherSession.CustomAttributes);

    SearchResults<SessionDto> activeSessions = await sessions.SearchAsync(new SearchSessionsPayload
    {
      IsActive = true,
      Limit = 1
    }, RequestOptions);
    Assert.True(activeSessions.Total > 1);

    SearchSessionsPayload searchSessions = new()
    {
      UserId = otherUser.Id,
      IsActive = true,
      Sort = [new SortOption<SessionSort>(SessionSort.UpdatedOn, SortDirection.Descending)],
      Offset = 0,
      Limit = 1
    };
    SearchResults<SessionDto> results = await sessions.SearchAsync(searchSessions, RequestOptions);
    SessionDto searched = Assert.Single(results.Items);
    Assert.Equal(otherSession.Id, searched.Id);
    Assert.Null(searched.RefreshToken);

    Assert.NotNull(await users.SignOutAsync(otherUser.Id, RequestOptions));

    otherSession = (await sessions.ReadAsync(otherSession.Id, RequestOptions))!;
    Assert.NotNull(otherSession);
    Assert.False(otherSession.IsActive);
    Assert.NotNull(otherSession.SignedOutBy);
    Assert.NotNull(otherSession.SignedOutOn);

    Assert.NotNull(await users.DeleteAsync(otherUser.Id, RequestOptions));

    Assert.Null(await sessions.ReadAsync(otherSession.Id, RequestOptions));

    using HttpClient contextualizedClient = new();
    KrakenarSettings.Subject = user.UniqueName;
    SessionClient contextualizedSessions = new(contextualizedClient, KrakenarSettings);

    session = (await contextualizedSessions.SignOutAsync(session.Id, RequestOptions))!;
    Assert.NotNull(session);
    Assert.Equal(user.Id, session.UpdatedBy.Id);
    Assert.False(session.IsActive);
    Assert.NotNull(session.SignedOutBy);
    Assert.Equal(user.Id, session.SignedOutBy.Id);
    Assert.NotNull(session.SignedOutOn);
    Assert.Equal(DateTime.UtcNow, session.SignedOutOn.Value, TimeSpan.FromSeconds(10));
  }
}
