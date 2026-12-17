using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Tokens;
using Krakenar.Core.Encryption;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Krakenar.Tokens;

[Trait(Traits.Category, Categories.Integration)]
public class TokenIntegrationTests : IntegrationTests
{
  private readonly IEncryptionManager _encryptionManager;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ITokenManager _tokenManager;
  private readonly ITokenService _tokenService;

  public TokenIntegrationTests()
  {
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
    _tokenService = ServiceProvider.GetRequiredService<ITokenService>();
  }

  [Fact(DisplayName = "It should create and validate a token.")]
  public async Task Given_Realm_When_CreateAndValidate_Then_ClaimsReturned()
  {
    CreatedToken created = await _tokenService.CreateAsync(new CreateTokenPayload
    {
      Subject = " user-42 ",
      Email = new EmailPayload("ada@example.com", isVerified: true),
      Audience = "kraken",
      Issuer = "kraken",
      LifetimeSeconds = 300,
      Claims = [new ClaimDto("scope", "read")]
    });
    Assert.False(string.IsNullOrWhiteSpace(created.Token));

    ValidatedToken validated = await _tokenService.ValidateAsync(new ValidateTokenPayload(created.Token)
    {
      Audience = "kraken",
      Issuer = "kraken"
    });
    Assert.Equal("user-42", validated.Subject);
    Assert.Equal("ada@example.com", validated.Email?.Address);
    Assert.True(validated.Email?.IsVerified);
    Assert.Contains(validated.Claims, claim => claim.Name == "scope" && claim.Value == "read");
  }

  [Fact(DisplayName = "It should blacklist a consumed token.")]
  public async Task Given_ConsumableToken_When_Consume_Then_Blacklisted()
  {
    CreatedToken created = await _tokenService.CreateAsync(new CreateTokenPayload
    {
      IsConsumable = true,
      Subject = "user-42",
      LifetimeSeconds = 300
    });

    ValidatedToken consumed = await _tokenService.ValidateAsync(new ValidateTokenPayload(created.Token) { Consume = true });
    Assert.Equal("user-42", consumed.Subject);

    await Assert.ThrowsAsync<SecurityTokenBlacklistedException>(
      () => _tokenService.ValidateAsync(new ValidateTokenPayload(created.Token)));
  }

  [Fact(DisplayName = "It should leave a non-consumable token reusable after consume.")]
  public async Task Given_NonConsumableToken_When_Consume_Then_StillValid()
  {
    CreatedToken created = await _tokenService.CreateAsync(new CreateTokenPayload
    {
      Subject = "user-42",
      LifetimeSeconds = 300
    });

    await _tokenService.ValidateAsync(new ValidateTokenPayload(created.Token) { Consume = true });
    ValidatedToken validated = await _tokenService.ValidateAsync(new ValidateTokenPayload(created.Token));
    Assert.Equal("user-42", validated.Subject);
  }

  [Fact(DisplayName = "It should reject a token signed with another secret.")]
  public async Task Given_WrongSecret_When_Validate_Then_SecurityTokenException()
  {
    CreatedToken created = await _tokenService.CreateAsync(new CreateTokenPayload
    {
      Subject = "user-42",
      Secret = _tokenManager.GenerateSecret(),
      LifetimeSeconds = 300
    });

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _tokenService.ValidateAsync(new ValidateTokenPayload(created.Token)));
    Assert.IsAssignableFrom<SecurityTokenException>(exception.InnerException);
  }

  [Fact(DisplayName = "It should validate a token from another realm when the original secret is supplied.")]
  public async Task Given_OtherRealm_When_ValidateWithSecret_Then_Validated()
  {
    string secret = _encryptionManager.Decrypt(Context.SigningKey.Value);
    CreatedToken created = await _tokenService.CreateAsync(new CreateTokenPayload
    {
      Subject = "user-42",
      LifetimeSeconds = 300
    });

    Realm otherRealm = await CreateRealmAsync("other");
    await UseRealmAsync(otherRealm);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _tokenService.ValidateAsync(new ValidateTokenPayload(created.Token)));
    Assert.IsAssignableFrom<SecurityTokenException>(exception.InnerException);

    ValidatedToken validated = await _tokenService.ValidateAsync(new ValidateTokenPayload(created.Token)
    {
      Secret = secret
    });
    Assert.Equal("user-42", validated.Subject);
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
