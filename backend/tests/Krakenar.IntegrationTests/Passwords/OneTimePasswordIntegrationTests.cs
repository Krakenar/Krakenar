using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Passwords;
using Krakenar.Contracts.Users;
using Krakenar.Core;
using Krakenar.Core.Encryption;
using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Passwords;

[Trait(Traits.Category, Categories.Integration)]
public class OneTimePasswordIntegrationTests : IntegrationTests
{
  private readonly IEncryptionManager _encryptionManager;
  private readonly IOneTimePasswordRepository _oneTimePasswordRepository;
  private readonly IOneTimePasswordService _oneTimePasswordService;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ITokenManager _tokenManager;
  private readonly IUserRepository _userRepository;
  private readonly IUserService _userService;

  private User _user = null!;

  public OneTimePasswordIntegrationTests()
  {
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _oneTimePasswordRepository = ServiceProvider.GetRequiredService<IOneTimePasswordRepository>();
    _oneTimePasswordService = ServiceProvider.GetRequiredService<IOneTimePasswordService>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
    _userRepository = ServiceProvider.GetRequiredService<IUserRepository>();
    _userService = ServiceProvider.GetRequiredService<IUserService>();
  }

  public override async Task InitializeAsync()
  {
    await base.InitializeAsync();

    _user = new UserBuilder()
      .WithRealm(Context.Realm)
      .WithUniqueName("ada")
      .WithEmail(new EmailPayload("ada@example.com", isVerified: true))
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _userRepository.SaveAsync(_user);
  }

  [Fact(DisplayName = "It should create a one-time password.")]
  public async Task Given_User_When_Create_Then_Created()
  {
    OneTimePasswordDto created = await _oneTimePasswordService.CreateAsync(new CreateOneTimePasswordPayload
    {
      User = "ada",
      Characters = "0123456789",
      Length = 6,
      ExpiresOn = DateTime.UtcNow.AddMinutes(10),
      MaximumAttempts = 3,
      CustomAttributes = [new CustomAttributeDto("purpose", "signin")]
    });

    Assert.False(string.IsNullOrWhiteSpace(created.Password));
    Assert.Equal(6, created.Password!.Length);
    Assert.Equal(_user.EntityId, created.User?.Id);
    Assert.Equal(3, created.MaximumAttempts);
    Assert.Equal(0, created.AttemptCount);
    Assert.False(created.HasValidationSucceeded);
    Assert.Contains(created.CustomAttributes, item => item.Key == "purpose" && item.Value == "signin");
    Assert.NotNull(created.Realm);
    Assert.Equal(Context.Realm!.Id.ToGuid(), created.Realm.Id);

    OneTimePasswordDto? read = await _oneTimePasswordService.ReadAsync(created.Id);
    Assert.NotNull(read);
    Assert.Null(read.Password);

    OneTimePassword? persisted = await _oneTimePasswordRepository.LoadAsync(new OneTimePasswordId(Context.RealmId, created.Id));
    Assert.NotNull(persisted);
    Assert.True(ServiceProvider.GetRequiredService<IPasswordManager>().Verify(created.Password, persisted.PasswordHash));
  }

  [Fact(DisplayName = "It should validate a one-time password.")]
  public async Task Given_OneTimePassword_When_Validate_Then_Succeeded()
  {
    OneTimePasswordDto created = await CreateAsync();

    OneTimePasswordDto validated = await _oneTimePasswordService.ValidateAsync(created.Id, new ValidateOneTimePasswordPayload(created.Password!)
    {
      CustomAttributes = [new CustomAttributeDto("device", "phone")]
    });
    Assert.True(validated.HasValidationSucceeded);
    Assert.Equal(1, validated.AttemptCount);
    Assert.Null(validated.Password);
    Assert.Contains(validated.CustomAttributes, item => item.Key == "device" && item.Value == "phone");

    OneTimePasswordAlreadyUsedException exception = await Assert.ThrowsAsync<OneTimePasswordAlreadyUsedException>(
      () => _oneTimePasswordService.ValidateAsync(created.Id, new ValidateOneTimePasswordPayload(created.Password!)));
    Assert.Equal(created.Id, exception.Data["OneTimePasswordId"]);
  }

  [Fact(DisplayName = "It should persist a failed attempt when the one-time password is incorrect.")]
  public async Task Given_WrongPassword_When_Validate_Then_AttemptPersisted()
  {
    OneTimePasswordDto created = await CreateAsync();

    IncorrectOneTimePasswordException exception = await Assert.ThrowsAsync<IncorrectOneTimePasswordException>(
      () => _oneTimePasswordService.ValidateAsync(created.Id, new ValidateOneTimePasswordPayload("000000")));
    Assert.Equal(created.Id, exception.Data["OneTimePasswordId"]);

    OneTimePasswordDto? read = await _oneTimePasswordService.ReadAsync(created.Id);
    Assert.NotNull(read);
    Assert.Equal(1, read.AttemptCount);
    Assert.False(read.HasValidationSucceeded);
  }

  [Fact(DisplayName = "It should throw MaximumAttemptsReachedException when the attempt limit is reached.")]
  public async Task Given_MaximumAttempts_When_ValidateAgain_Then_MaximumAttemptsReachedException()
  {
    OneTimePasswordDto created = await _oneTimePasswordService.CreateAsync(new CreateOneTimePasswordPayload
    {
      User = "ada",
      Characters = "0123456789",
      Length = 6,
      MaximumAttempts = 1
    });

    await Assert.ThrowsAsync<IncorrectOneTimePasswordException>(
      () => _oneTimePasswordService.ValidateAsync(created.Id, new ValidateOneTimePasswordPayload("000000")));

    MaximumAttemptsReachedException exception = await Assert.ThrowsAsync<MaximumAttemptsReachedException>(
      () => _oneTimePasswordService.ValidateAsync(created.Id, new ValidateOneTimePasswordPayload(created.Password!)));
    Assert.Equal(created.Id, exception.Data["OneTimePasswordId"]);
  }

  [Fact(DisplayName = "It should throw OneTimePasswordIsExpiredException when the one-time password is expired.")]
  public async Task Given_ExpiredOneTimePassword_When_Validate_Then_OneTimePasswordIsExpiredException()
  {
    OneTimePasswordDto created = await _oneTimePasswordService.CreateAsync(new CreateOneTimePasswordPayload
    {
      User = "ada",
      Characters = "0123456789",
      Length = 6,
      ExpiresOn = DateTime.UtcNow.AddSeconds(1)
    });

    await Task.Delay(TimeSpan.FromSeconds(2));

    OneTimePasswordIsExpiredException exception = await Assert.ThrowsAsync<OneTimePasswordIsExpiredException>(
      () => _oneTimePasswordService.ValidateAsync(created.Id, new ValidateOneTimePasswordPayload(created.Password!)));
    Assert.Equal(created.Id, exception.Data["OneTimePasswordId"]);
  }

  [Fact(DisplayName = "It should throw EntityNotFoundException when the user does not exist.")]
  public async Task Given_UnknownUser_When_Create_Then_EntityNotFoundException()
  {
    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _oneTimePasswordService.CreateAsync(new CreateOneTimePasswordPayload { User = "missing" }));
  }

  [Fact(DisplayName = "It should return null when the one-time password was not found.")]
  public async Task Given_Unknown_When_Read_Then_NullReturned()
  {
    Assert.Null(await _oneTimePasswordService.ReadAsync(Guid.NewGuid()));
  }

  [Fact(DisplayName = "It should delete one-time passwords when the user is deleted.")]
  public async Task Given_UserOneTimePassword_When_DeleteUser_Then_Removed()
  {
    OneTimePasswordDto created = await CreateAsync();

    await _userService.DeleteAsync(_user.EntityId);

    Assert.Null(await _oneTimePasswordService.ReadAsync(created.Id));
    Assert.Empty(await _oneTimePasswordRepository.LoadAsync(_user.Id));
  }

  [Fact(DisplayName = "It should not return a one-time password from another realm.")]
  public async Task Given_OtherRealmOneTimePassword_When_Read_Then_NullReturned()
  {
    Realm otherRealm = await CreateRealmAsync("other");
    Guid foreignId = await CreateInRealmAsync(otherRealm, "foreign");

    Assert.Null(await _oneTimePasswordService.ReadAsync(foreignId));
  }

  private async Task<OneTimePasswordDto> CreateAsync()
  {
    return await _oneTimePasswordService.CreateAsync(new CreateOneTimePasswordPayload
    {
      User = "ada",
      Characters = "0123456789",
      Length = 6,
      ExpiresOn = DateTime.UtcNow.AddMinutes(10),
      MaximumAttempts = 3
    });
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

  private async Task<Guid> CreateInRealmAsync(Realm realm, string uniqueName)
  {
    Realm original = Context.Realm!;
    await UseRealmAsync(realm);

    User user = new UserBuilder()
      .WithRealm(Context.Realm)
      .WithUniqueName(uniqueName)
      .WithEmail(new EmailPayload($"{uniqueName}@example.com", isVerified: true))
      .WithCreatedOn(Context.Timestamp)
      .WithParty(Context.Party)
      .Build();
    await _userRepository.SaveAsync(user);

    OneTimePasswordDto created = await _oneTimePasswordService.CreateAsync(new CreateOneTimePasswordPayload
    {
      User = uniqueName,
      Characters = "0123456789",
      Length = 6
    });

    await UseRealmAsync(original);
    return created.Id;
  }

  private async Task UseRealmAsync(Realm realm)
  {
    Context.Realm = realm;
    ResolvedRealm? resolved = await _realmQuerier.ResolveAsync(realm.UniqueSlug.Value);
    Assert.NotNull(resolved);
    Context.RealmRowId = resolved.RowId;
  }
}
