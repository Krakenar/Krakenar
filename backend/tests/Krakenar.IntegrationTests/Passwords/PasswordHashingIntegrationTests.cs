using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Settings;
using Krakenar.Contracts.Users;
using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Users;
using Krakenar.Infrastructure.Passwords;
using Krakenar.Infrastructure.Passwords.Argon2id;
using Krakenar.Infrastructure.Passwords.Pbkdf2;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Passwords;

[Trait(Traits.Category, Categories.Integration)]
public class PasswordHashingIntegrationTests : IntegrationTests
{
  private const string CurrentPassword = "P@s$W0rD";
  private const string NextPassword = "N3w!PassX";

  private readonly IRealmRepository _realmRepository;
  private readonly IRealmService _realmService;
  private readonly IUserRepository _userRepository;
  private readonly IUserService _userService;

  public PasswordHashingIntegrationTests()
  {
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _realmService = ServiceProvider.GetRequiredService<IRealmService>();
    _userRepository = ServiceProvider.GetRequiredService<IUserRepository>();
    _userService = ServiceProvider.GetRequiredService<IUserService>();
  }

  [Fact(DisplayName = "It should persist a PBKDF2 hash when the realm hashing strategy is PBKDF2.")]
  public async Task Given_Pbkdf2Strategy_When_ResetPassword_Then_Pbkdf2HashPersisted()
  {
    UserDto user = await CreateConfirmedUserAsync("ada");

    await _userService.ResetPasswordAsync(user.Id, new ResetUserPasswordPayload(CurrentPassword));

    User persisted = await LoadUserAsync(user.Id);
    Assert.NotNull(persisted.PasswordHash);
    Assert.StartsWith($"{Pbkdf2Password.Key}{Password.Separator}", persisted.PasswordHash);

    UserDto authenticated = await _userService.AuthenticateAsync(new AuthenticateUserPayload("ada", CurrentPassword));
    Assert.Equal(user.Id, authenticated.Id);
  }

  [Fact(DisplayName = "It should persist an Argon2id hash when the realm hashing strategy is Argon2id.")]
  public async Task Given_Argon2idStrategy_When_ResetPassword_Then_Argon2idHashPersisted()
  {
    await SetHashingStrategyAsync(Argon2idPassword.Key);
    UserDto user = await CreateConfirmedUserAsync("grace");

    await _userService.ResetPasswordAsync(user.Id, new ResetUserPasswordPayload(CurrentPassword));

    User persisted = await LoadUserAsync(user.Id);
    Assert.NotNull(persisted.PasswordHash);
    Assert.StartsWith($"{Argon2idPassword.Key}{Password.Separator}", persisted.PasswordHash);

    UserDto authenticated = await _userService.AuthenticateAsync(new AuthenticateUserPayload("grace", CurrentPassword));
    Assert.Equal(user.Id, authenticated.Id);
  }

  [Fact(DisplayName = "It should authenticate a PBKDF2 password after the realm hashing strategy changes to Argon2id.")]
  public async Task Given_Pbkdf2Hash_When_StrategyChanged_Then_Authenticated()
  {
    UserDto user = await CreateConfirmedUserAsync("ada");
    await _userService.ResetPasswordAsync(user.Id, new ResetUserPasswordPayload(CurrentPassword));

    await SetHashingStrategyAsync(Argon2idPassword.Key);

    UserDto authenticated = await _userService.AuthenticateAsync(new AuthenticateUserPayload("ada", CurrentPassword));
    Assert.Equal(user.Id, authenticated.Id);

    await _userService.ResetPasswordAsync(user.Id, new ResetUserPasswordPayload(NextPassword));
    User persisted = await LoadUserAsync(user.Id);
    Assert.NotNull(persisted.PasswordHash);
    Assert.StartsWith($"{Argon2idPassword.Key}{Password.Separator}", persisted.PasswordHash);

    UserDto reauthenticated = await _userService.AuthenticateAsync(new AuthenticateUserPayload("ada", NextPassword));
    Assert.Equal(user.Id, reauthenticated.Id);
  }

  [Fact(DisplayName = "It should reload the updated hashing strategy from the realm event stream.")]
  public async Task Given_UpdatedHashingStrategy_When_LoadRealm_Then_HashingStrategyPreserved()
  {
    await SetHashingStrategyAsync(Argon2idPassword.Key);

    Realm persisted = Assert.IsType<Realm>(await _realmRepository.LoadAsync(Context.Realm!.Id));
    Assert.Equal(Argon2idPassword.Key, persisted.PasswordSettings.HashingStrategy);
  }

  [Fact(DisplayName = "It should throw PasswordStrategyNotSupportedException when the realm hashing strategy is unknown.")]
  public async Task Given_UnknownStrategy_When_ResetPassword_Then_PasswordStrategyNotSupportedException()
  {
    UserDto user = await CreateConfirmedUserAsync("ada");
    await SetHashingStrategyAsync("Unknown");

    PasswordStrategyNotSupportedException exception = await Assert.ThrowsAsync<PasswordStrategyNotSupportedException>(
      () => _userService.ResetPasswordAsync(user.Id, new ResetUserPasswordPayload(CurrentPassword)));
    Assert.Equal("Unknown", exception.Data["AttemptedStrategy"]);

    User persisted = await LoadUserAsync(user.Id);
    Assert.Null(persisted.PasswordHash);
  }

  private async Task<UserDto> CreateConfirmedUserAsync(string uniqueName)
  {
    CreateOrReplaceUserResult result = await _userService.CreateOrReplaceAsync(new CreateOrReplaceUserPayload
    {
      UniqueName = uniqueName,
      Email = new EmailPayload($"{uniqueName}@example.com", isVerified: true)
    }, Guid.NewGuid());
    Assert.True(result.Created);
    return result.User;
  }

  private async Task<User> LoadUserAsync(Guid id)
  {
    User? user = await _userRepository.LoadAsync(new UserId(Context.RealmId, id));
    return Assert.IsType<User>(user);
  }

  private async Task SetHashingStrategyAsync(string hashingStrategy)
  {
    Realm realm = Context.Realm!;
    PasswordSettingsDto settings = new(realm.PasswordSettings)
    {
      HashingStrategy = hashingStrategy
    };

    Context.Realm = null;
    Context.RealmRowId = null;
    RealmDto updated = await _realmService.UpdateAsync(realm.Id.ToGuid(), new UpdateRealmPayload { PasswordSettings = settings });
    Assert.Equal(hashingStrategy, updated.PasswordSettings.HashingStrategy);

    RealmDto? read = await _realmService.ReadAsync(realm.Id.ToGuid());
    Assert.NotNull(read);
    Assert.Equal(hashingStrategy, read.PasswordSettings.HashingStrategy);

    realm.Update(
      displayName: null,
      description: null,
      url: null,
      uniqueNameSettings: null,
      passwordSettings: new PasswordSettings(read.PasswordSettings),
      requireUniqueEmail: null,
      requireConfirmedAccount: null,
      customAttributes: null,
      Context.Timestamp,
      Context.Party);
    realm.ClearChanges();

    Context.Realm = realm;
    IRealmQuerier realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    ResolvedRealm? resolved = await realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
    Assert.Equal(hashingStrategy, Context.PasswordSettings.HashingStrategy);
  }
}
