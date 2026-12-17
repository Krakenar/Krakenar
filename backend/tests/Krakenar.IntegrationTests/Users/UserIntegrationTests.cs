using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Users;
using Krakenar.Core;
using Krakenar.Core.Encryption;
using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.Core.Sessions;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Users;

[Trait(Traits.Category, Categories.Integration)]
public class UserIntegrationTests : IntegrationTests
{
  private const string CurrentPassword = "P@s$W0rD";
  private const string NextPassword = "N3w!PassX";

  private readonly IEncryptionManager _encryptionManager;
  private readonly IOneTimePasswordRepository _oneTimePasswordRepository;
  private readonly IPasswordManager _passwordManager;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly IRoleRepository _roleRepository;
  private readonly ISessionRepository _sessionRepository;
  private readonly ITokenManager _tokenManager;
  private readonly IUserRepository _userRepository;
  private readonly IUserService _userService;

  private Role _role = null!;
  private User _user = null!;

  public UserIntegrationTests()
  {
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _oneTimePasswordRepository = ServiceProvider.GetRequiredService<IOneTimePasswordRepository>();
    _passwordManager = ServiceProvider.GetRequiredService<IPasswordManager>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _roleRepository = ServiceProvider.GetRequiredService<IRoleRepository>();
    _sessionRepository = ServiceProvider.GetRequiredService<ISessionRepository>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
    _userRepository = ServiceProvider.GetRequiredService<IUserRepository>();
    _userService = ServiceProvider.GetRequiredService<IUserService>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _role = new RoleBuilder()
      .WithRealm(Context.Realm)
      .WithUniqueName("member")
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _roleRepository.SaveAsync(_role);

    _user = CreateUser("ada", "ada@example.com", verified: true);
    _user.SetPassword(_passwordManager.ValidateAndHash(CurrentPassword), Context.Timestamp, Context.Party);
    _user.SetIdentifier(new Identifier("employee_id"), new CustomIdentifierValue("E-100"), Context.Timestamp, Context.Party);
    await _userRepository.SaveAsync(_user);
  }

  [Fact(DisplayName = "It should create a new user.")]
  public async Task Given_NotExist_When_CreateOrReplace_Then_Created()
  {
    CreateOrReplaceUserPayload payload = new()
    {
      UniqueName = "grace",
      Email = new EmailPayload(" grace@example.com ", isVerified: true),
      FirstName = " Grace ",
      LastName = " Hopper ",
      Gender = "Female",
      Locale = "en",
      CustomAttributes = [new CustomAttributeDto("team", "compilers")]
    };

    Guid id = Guid.NewGuid();
    CreateOrReplaceUserResult result = await _userService.CreateOrReplaceAsync(payload, id);
    Assert.True(result.Created);

    UserDto user = result.User;
    Assert.Equal(id, user.Id);
    Assert.Equal("grace", user.UniqueName);
    Assert.Equal("grace@example.com", user.Email?.Address);
    Assert.True(user.Email?.IsVerified);
    Assert.Equal("Grace", user.FirstName);
    Assert.Equal("Hopper", user.LastName);
    Assert.Equal("female", user.Gender);
    Assert.Equal("en", user.Locale?.Code);
    Assert.False(user.HasPassword);
    Assert.Contains(user.CustomAttributes, item => item.Key == "team" && item.Value == "compilers");
    Assert.NotNull(user.Realm);
    Assert.Equal(Context.Realm!.Id.ToGuid(), user.Realm.Id);
    AssertActor(user.CreatedBy);

    User? persisted = await _userRepository.LoadAsync("grace");
    Assert.NotNull(persisted);
    Assert.Equal(id, persisted.EntityId);
    Assert.False(persisted.HasPassword);
  }

  [Fact(DisplayName = "It should replace an existing user.")]
  public async Task Given_Exist_When_CreateOrReplace_Then_Replaced()
  {
    CreateOrReplaceUserPayload payload = new()
    {
      UniqueName = "ada.lovelace",
      Email = new EmailPayload("ada.lovelace@example.com", isVerified: true),
      FirstName = "Ada",
      LastName = "Lovelace",
      CustomAttributes = [new CustomAttributeDto("team", "analysis")]
    };

    CreateOrReplaceUserResult result = await _userService.CreateOrReplaceAsync(payload, _user.EntityId);
    Assert.False(result.Created);
    Assert.Equal("ada.lovelace", result.User.UniqueName);
    Assert.Equal("ada.lovelace@example.com", result.User.Email?.Address);
    Assert.Equal("Ada", result.User.FirstName);
    Assert.Equal("Lovelace", result.User.LastName);
    Assert.True(result.User.HasPassword);

    User? persisted = await _userRepository.LoadAsync(_user.Id);
    Assert.NotNull(persisted);
    Assert.Equal("ada.lovelace", persisted.UniqueName.Value);
    Assert.Equal("analysis", persisted.CustomAttributes[new Identifier("team")].Value);
  }

  [Fact(DisplayName = "It should update an existing user.")]
  public async Task Given_User_When_Update_Then_Updated()
  {
    UpdateUserPayload payload = new()
    {
      UniqueName = "ada.updated",
      FirstName = new Optional<string>(" Augusta "),
      Email = new Optional<EmailPayload>(new EmailPayload("augusta@example.com", isVerified: true)),
      CustomAttributes = [new CustomAttributeDto("team", "notes")]
    };

    UserDto user = await _userService.UpdateAsync(_user.EntityId, payload);
    Assert.Equal("ada.updated", user.UniqueName);
    Assert.Equal("Augusta", user.FirstName);
    Assert.Equal("augusta@example.com", user.Email?.Address);
    Assert.Contains(user.CustomAttributes, item => item.Key == "team" && item.Value == "notes");

    User? persisted = await _userRepository.LoadAsync(_user.Id);
    Assert.NotNull(persisted);
    Assert.Equal("ada.updated", persisted.UniqueName.Value);
  }

  [Fact(DisplayName = "It should delete the user and remove sessions and one-time passwords.")]
  public async Task Given_UserWithSessionAndOtp_When_Delete_Then_DeletedAndChildrenRemoved()
  {
    Session session = new SessionBuilder()
      .WithUser(_user)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _sessionRepository.SaveAsync(session);

    OneTimePassword oneTimePassword = new(
      OneTimePasswordId.NewId(Context.RealmId),
      _passwordManager.Hash("123456"),
      _user,
      DateTime.UtcNow.AddMinutes(10),
      maximumAttempts: 3,
      customAttributes: null,
      Context.Timestamp,
      Context.Party);
    await _oneTimePasswordRepository.SaveAsync(oneTimePassword);

    UserDto deleted = await _userService.DeleteAsync(_user.EntityId);
    Assert.Equal(_user.EntityId, deleted.Id);

    Assert.Null(await _userService.ReadAsync(_user.EntityId));
    Assert.Null(await _userRepository.LoadAsync(_user.UniqueName.Value));
    Assert.Empty(await _sessionRepository.LoadAsync(_user.Id, isActive: null));
    Assert.Empty(await _oneTimePasswordRepository.LoadAsync(_user.Id));
  }

  [Fact(DisplayName = "It should return the user found by identifier.")]
  public async Task Given_User_When_ReadById_Then_Returned()
  {
    UserDto? user = await _userService.ReadAsync(_user.EntityId);
    Assert.NotNull(user);
    Assert.Equal(_user.EntityId, user.Id);
    Assert.Equal(_user.UniqueName.Value, user.UniqueName);
    Assert.Contains(user.CustomIdentifiers, item => item.Key == "employee_id" && item.Value == "E-100");
  }

  [Fact(DisplayName = "It should return the user found by unique name.")]
  public async Task Given_User_When_ReadByUniqueName_Then_Returned()
  {
    UserDto? user = await _userService.ReadAsync(uniqueName: "ADA");
    Assert.NotNull(user);
    Assert.Equal(_user.EntityId, user.Id);
  }

  [Fact(DisplayName = "It should return the user found by email.")]
  public async Task Given_User_When_ReadByEmail_Then_Returned()
  {
    UserDto? user = await _userService.ReadAsync(uniqueName: "ADA@EXAMPLE.COM");
    Assert.NotNull(user);
    Assert.Equal(_user.EntityId, user.Id);
  }

  [Fact(DisplayName = "It should return the user found by custom identifier.")]
  public async Task Given_User_When_ReadByCustomIdentifier_Then_Returned()
  {
    UserDto? user = await _userService.ReadAsync(customIdentifier: new CustomIdentifierDto("employee_id", "E-100"));
    Assert.NotNull(user);
    Assert.Equal(_user.EntityId, user.Id);
  }

  [Fact(DisplayName = "It should return null when the user was not found.")]
  public async Task Given_Unknown_When_Read_Then_NullReturned()
  {
    Assert.Null(await _userService.ReadAsync(Guid.NewGuid(), "missing"));
  }

  [Fact(DisplayName = "It should return the correct search results.")]
  public async Task Given_Users_When_Search_Then_CorrectResults()
  {
    User grace = CreateUser("grace", "grace@example.com", verified: true);
    User alan = CreateUser("alan", "alan@example.com", verified: true);
    grace.Assign(_role, Context.Timestamp, Context.Party);
    await _userRepository.SaveAsync([grace, alan]);

    SearchUsersPayload payload = new()
    {
      Ids = [_user.EntityId, grace.EntityId, alan.EntityId],
      RoleId = _role.EntityId,
      HasPassword = false,
      IsConfirmed = true,
      Sort = [new SortOption<UserSort>(UserSort.UniqueName, SortDirection.Ascending)],
      Offset = 0,
      Limit = 1
    };

    SearchResults<UserDto> results = await _userService.SearchAsync(payload);
    Assert.Equal(1, results.Total);
    Assert.Equal(grace.EntityId, Assert.Single(results.Items).Id);

    SearchResults<UserDto> page = await _userService.SearchAsync(new SearchUsersPayload
    {
      Ids = [_user.EntityId, grace.EntityId, alan.EntityId],
      Search = new TextSearch(["ada"], SearchMode.All),
      Sort = [new SortOption<UserSort>(UserSort.UniqueName)],
      Limit = 10
    });
    Assert.Equal(1, page.Total);
    Assert.Equal(_user.EntityId, Assert.Single(page.Items).Id);
  }

  [Fact(DisplayName = "It should return an empty search result when no user matches.")]
  public async Task Given_NoMatch_When_Search_Then_EmptyResults()
  {
    SearchResults<UserDto> results = await _userService.SearchAsync(new SearchUsersPayload
    {
      Search = new TextSearch(["zzzz"], SearchMode.All),
      Limit = 10
    });
    Assert.Equal(0, results.Total);
    Assert.Empty(results.Items);
  }

  [Fact(DisplayName = "It should authenticate a confirmed user.")]
  public async Task Given_ConfirmedUser_When_Authenticate_Then_Authenticated()
  {
    UserDto user = await _userService.AuthenticateAsync(new AuthenticateUserPayload("ada", CurrentPassword));
    Assert.Equal(_user.EntityId, user.Id);
    Assert.NotNull(user.AuthenticatedOn);
    Assert.Equal(Context.Timestamp.ToUniversalTime(), user.AuthenticatedOn.Value, TimeSpan.FromSeconds(10));
  }

  [Fact(DisplayName = "It should throw IncorrectUserPasswordException when the password is wrong.")]
  public async Task Given_WrongPassword_When_Authenticate_Then_IncorrectUserPasswordException()
  {
    IncorrectUserPasswordException exception = await Assert.ThrowsAsync<IncorrectUserPasswordException>(
      () => _userService.AuthenticateAsync(new AuthenticateUserPayload("ada", NextPassword)));
    Assert.Equal(_user.EntityId, exception.Data["UserId"]);
  }

  [Fact(DisplayName = "It should throw UserIsNotConfirmedException when the account is not confirmed.")]
  public async Task Given_UnconfirmedUser_When_Authenticate_Then_UserIsNotConfirmedException()
  {
    User pending = CreateUser("pending", "pending@example.com", verified: false);
    pending.SetPassword(_passwordManager.ValidateAndHash(CurrentPassword), Context.Timestamp, Context.Party);
    await _userRepository.SaveAsync(pending);

    UserIsNotConfirmedException exception = await Assert.ThrowsAsync<UserIsNotConfirmedException>(
      () => _userService.AuthenticateAsync(new AuthenticateUserPayload("pending", CurrentPassword)));
    Assert.Equal(pending.EntityId, exception.Data["UserId"]);
  }

  [Fact(DisplayName = "It should reset the user password.")]
  public async Task Given_User_When_ResetPassword_Then_PasswordChanged()
  {
    UserDto user = await _userService.ResetPasswordAsync(_user.EntityId, new ResetUserPasswordPayload(NextPassword));
    Assert.True(user.HasPassword);

    UserDto authenticated = await _userService.AuthenticateAsync(new AuthenticateUserPayload("ada", NextPassword));
    Assert.Equal(_user.EntityId, authenticated.Id);
  }

  [Fact(DisplayName = "It should change the user password.")]
  public async Task Given_CurrentPassword_When_ChangePassword_Then_PasswordChanged()
  {
    UserDto user = await _userService.ChangePasswordAsync(
      _user.EntityId,
      new ChangeUserPasswordPayload(NextPassword, CurrentPassword));
    Assert.True(user.HasPassword);

    UserDto authenticated = await _userService.AuthenticateAsync(new AuthenticateUserPayload("ada", NextPassword));
    Assert.Equal(_user.EntityId, authenticated.Id);

    await Assert.ThrowsAsync<IncorrectUserPasswordException>(
      () => _userService.AuthenticateAsync(new AuthenticateUserPayload("ada", CurrentPassword)));
  }

  [Fact(DisplayName = "It should assign and unassign a role.")]
  public async Task Given_Role_When_AssignAndUnassign_Then_Persisted()
  {
    UserDto assigned = await _userService.AssignRoleAsync(_user.EntityId, _role.UniqueName.Value);
    Assert.Contains(assigned.Roles, role => role.Id == _role.EntityId);

    User? persisted = await _userRepository.LoadAsync(_user.Id);
    Assert.NotNull(persisted);
    Assert.True(persisted.HasRole(_role));

    UserDto unassigned = await _userService.UnassignAsync(_user.EntityId, _role.EntityId.ToString());
    Assert.DoesNotContain(unassigned.Roles, role => role.Id == _role.EntityId);

    persisted = await _userRepository.LoadAsync(_user.Id);
    Assert.NotNull(persisted);
    Assert.False(persisted.HasRole(_role));
  }

  [Fact(DisplayName = "It should save and remove a custom identifier.")]
  public async Task Given_User_When_SaveAndRemoveIdentifier_Then_Persisted()
  {
    UserDto saved = await _userService.SaveIdentifierAsync(_user.EntityId, " badge ", new SaveUserIdentifierPayload(" B-42 "));
    Assert.Contains(saved.CustomIdentifiers, item => item.Key == "badge" && item.Value == "B-42");

    UserDto removed = await _userService.RemoveIdentifierAsync(_user.EntityId, "badge");
    Assert.DoesNotContain(removed.CustomIdentifiers, item => item.Key == "badge");

    User? persisted = await _userRepository.LoadAsync(_user.Id);
    Assert.NotNull(persisted);
    Assert.False(persisted.CustomIdentifiers.ContainsKey(new Identifier("badge")));
  }

  [Fact(DisplayName = "It should disable and enable a user.")]
  public async Task Given_User_When_DisableAndEnable_Then_Persisted()
  {
    UserDto disabled = await _userService.DisableAsync(_user.EntityId);
    Assert.True(disabled.IsDisabled);
    Assert.NotNull(disabled.DisabledOn);

    await Assert.ThrowsAsync<UserIsDisabledException>(
      () => _userService.AuthenticateAsync(new AuthenticateUserPayload("ada", CurrentPassword)));

    UserDto enabled = await _userService.EnableAsync(_user.EntityId);
    Assert.False(enabled.IsDisabled);
    Assert.Null(enabled.DisabledOn);
  }

  [Fact(DisplayName = "It should sign out the user's active sessions.")]
  public async Task Given_ActiveSession_When_SignOut_Then_SessionInactive()
  {
    Session session = new SessionBuilder()
      .WithUser(_user)
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _sessionRepository.SaveAsync(session);

    UserDto user = await _userService.SignOutAsync(_user.EntityId);
    Assert.Equal(_user.EntityId, user.Id);

    Session? persisted = await _sessionRepository.LoadAsync(session.Id);
    Assert.NotNull(persisted);
    Assert.False(persisted.IsActive);
  }

  [Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException when a unique name conflict occurs.")]
  public async Task Given_UniqueNameConflict_When_CreateOrReplace_Then_UniqueNameAlreadyUsedException()
  {
    CreateOrReplaceUserPayload payload = new() { UniqueName = _user.UniqueName.Value };
    Guid id = Guid.NewGuid();

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _userService.CreateOrReplaceAsync(payload, id));
    AssertUniqueNameConflict(exception, id, _user.EntityId, payload.UniqueName);
  }

  [Fact(DisplayName = "It should throw UniqueNameAlreadyUsedException when updating to a unique name that is already used.")]
  public async Task Given_UniqueNameConflict_When_Update_Then_UniqueNameAlreadyUsedException()
  {
    User grace = CreateUser("grace", "grace@example.com", verified: true);
    await _userRepository.SaveAsync(grace);

    UniqueNameAlreadyUsedException exception = await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(
      () => _userService.UpdateAsync(_user.EntityId, new UpdateUserPayload { UniqueName = grace.UniqueName.Value }));
    AssertUniqueNameConflict(exception, _user.EntityId, grace.EntityId, grace.UniqueName.Value);
  }

  [Fact(DisplayName = "It should throw EmailAddressAlreadyUsedException when an email conflict occurs.")]
  public async Task Given_EmailConflict_When_CreateOrReplace_Then_EmailAddressAlreadyUsedException()
  {
    CreateOrReplaceUserPayload payload = new()
    {
      UniqueName = "grace",
      Email = new EmailPayload("ADA@EXAMPLE.COM", isVerified: true)
    };
    Guid id = Guid.NewGuid();

    EmailAddressAlreadyUsedException exception = await Assert.ThrowsAsync<EmailAddressAlreadyUsedException>(
      () => _userService.CreateOrReplaceAsync(payload, id));
    Assert.Equal(id, exception.Data["UserId"]);
    Assert.Equal("ADA@EXAMPLE.COM", exception.Data["AttemptedValue"]);
    Assert.Contains(_user.EntityId, Assert.IsAssignableFrom<IEnumerable<Guid>>(exception.Data["ConflictIds"]!));
  }

  [Fact(DisplayName = "It should throw CustomIdentifierAlreadyUsedException when a custom identifier conflict occurs.")]
  public async Task Given_CustomIdentifierConflict_When_SaveIdentifier_Then_CustomIdentifierAlreadyUsedException()
  {
    User grace = CreateUser("grace", "grace@example.com", verified: true);
    await _userRepository.SaveAsync(grace);

    CustomIdentifierAlreadyUsedException exception = await Assert.ThrowsAsync<CustomIdentifierAlreadyUsedException>(
      () => _userService.SaveIdentifierAsync(grace.EntityId, "employee_id", new SaveUserIdentifierPayload("E-100")));
    Assert.Equal(grace.EntityId, exception.Data["EntityId"]);
    Assert.Equal(_user.EntityId, exception.Data["ConflictId"]);
    Assert.Equal("employee_id", exception.Data["AttemptedKey"]);
    Assert.Equal("E-100", exception.Data["AttemptedValue"]);
  }

  [Fact(DisplayName = "It should throw TooManyResultsException when multiple users were read.")]
  public async Task Given_MultipleResults_When_Read_Then_TooManyResultsException()
  {
    User grace = CreateUser("grace", "grace@example.com", verified: true);
    await _userRepository.SaveAsync(grace);

    TooManyResultsException<UserDto> exception = await Assert.ThrowsAsync<TooManyResultsException<UserDto>>(
      () => _userService.ReadAsync(_user.EntityId, grace.UniqueName.Value));
    Assert.Equal(1, exception.Data["ExpectedCount"]);
    Assert.Equal(2, exception.Data["ActualCount"]);
  }

  [Fact(DisplayName = "It should not return a user from another realm.")]
  public async Task Given_OtherRealmUser_When_Read_Then_NullReturned()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    User foreign = await SaveUserInRealmAsync(otherRealm, "foreign", "foreign@example.com");

    Assert.Null(await _userService.ReadAsync(foreign.EntityId));
    Assert.Null(await _userService.ReadAsync(uniqueName: foreign.UniqueName.Value));

    SearchResults<UserDto> results = await _userService.SearchAsync(new SearchUsersPayload { Limit = 10 });
    Assert.DoesNotContain(results.Items, item => item.Id == foreign.EntityId);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when updating a user from another realm.")]
  public async Task Given_OtherRealmUser_When_Update_Then_EntityNotFoundException()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    User foreign = await SaveUserInRealmAsync(otherRealm, "foreign", "foreign@example.com");

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _userService.UpdateAsync(foreign.EntityId, new UpdateUserPayload { FirstName = new Optional<string>("Hijacked") }));

    await UseRealmAsync(otherRealm);
    User? persisted = await _userRepository.LoadAsync(foreign.Id);
    Assert.NotNull(persisted);
    Assert.Null(persisted.FirstName);
  }

  [Fact(DisplayName = "It should create a user when the same unique name exists in another realm.")]
  public async Task Given_SameUniqueNameInOtherRealm_When_CreateOrReplace_Then_Created()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    await SaveUserInRealmAsync(otherRealm, "shared", "shared.other@example.com");

    CreateOrReplaceUserPayload payload = new()
    {
      UniqueName = "shared",
      Email = new EmailPayload("shared@example.com", isVerified: true)
    };
    Guid id = Guid.NewGuid();

    CreateOrReplaceUserResult result = await _userService.CreateOrReplaceAsync(payload, id);
    Assert.True(result.Created);
    Assert.Equal(id, result.User.Id);
  }

  private User CreateUser(string uniqueName, string email, bool verified)
  {
    return new UserBuilder()
      .WithRealm(Context.Realm)
      .WithUniqueName(uniqueName)
      .WithEmail(new EmailPayload(email, verified))
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
  }

  private static void AssertActor(ActorDto actor)
  {
    Assert.Equal(ActorType.User, actor.Type);
    Assert.Equal("admin", actor.DisplayName);
  }

  private void AssertUniqueNameConflict(UniqueNameAlreadyUsedException exception, Guid entityId, Guid conflictId, string uniqueName)
  {
    Assert.Equal(Context.RealmId, exception.Data["RealmId"]);
    Assert.Equal(User.EntityType, exception.Data["EntityType"]);
    Assert.Equal(entityId, exception.Data["EntityId"]);
    Assert.Equal(conflictId, exception.Data["ConflictId"]);
    Assert.Equal(uniqueName, exception.Data["AttemptedValue"]);
    Assert.Equal(nameof(User.UniqueName), exception.Data["PropertyName"]);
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

  private async Task<User> SaveUserInRealmAsync(Realm realm, string uniqueName, string email)
  {
    Realm original = Context.Realm!;
    await UseRealmAsync(realm);

    User user = CreateUser(uniqueName, email, verified: true);
    await _userRepository.SaveAsync(user);

    await UseRealmAsync(original);
    return user;
  }

  private async Task UseRealmAsync(Realm realm)
  {
    Context.Realm = realm;
    ResolvedRealm? resolved = await _realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
  }
}
