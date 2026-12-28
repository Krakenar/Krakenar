using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Tokens;
using Krakenar.Core;
using Krakenar.Core.Encryption;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.EntityFrameworkCore;
using Krakenar.Infrastructure.Tokens;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Krakenar.Tokens;

[Trait(Traits.Category, Categories.Integration)]
public class TokenIntegrationTests : IntegrationTests
{
  private readonly IEncryptionManager _encryptionManager;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;
  private readonly ITokenBlacklist _tokenBlacklist;
  private readonly ITokenManager _tokenManager;
  private readonly ITokenService _tokenService;
  private readonly KrakenarContext _database;

  public TokenIntegrationTests()
  {
    _encryptionManager = ServiceProvider.GetRequiredService<IEncryptionManager>();
    _realmQuerier = ServiceProvider.GetRequiredService<IRealmQuerier>();
    _realmRepository = ServiceProvider.GetRequiredService<IRealmRepository>();
    _tokenBlacklist = ServiceProvider.GetRequiredService<ITokenBlacklist>();
    _tokenManager = ServiceProvider.GetRequiredService<ITokenManager>();
    _tokenService = ServiceProvider.GetRequiredService<ITokenService>();
    _database = ServiceProvider.GetRequiredService<KrakenarContext>();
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

  [Fact(DisplayName = "It should throw InvalidTokenException when the token is malformed.")]
  public async Task Given_MalformedToken_When_Validate_Then_InvalidTokenException()
  {
    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _tokenService.ValidateAsync(new ValidateTokenPayload("not-a-jwt")));
    AssertInvalidToken<SecurityTokenMalformedException>(exception);
  }

  [Fact(DisplayName = "It should throw InvalidTokenException when the token is well formed but the algorithm is incorrect.")]
  public async Task Given_IncorrectAlgorithm_When_Validate_Then_InvalidTokenException()
  {
    CreatedToken created = await _tokenService.CreateAsync(new CreateTokenPayload
    {
      Subject = "user-42",
      LifetimeSeconds = 300
    });
    string[] parts = created.Token.Split('.');
    string rewritten = $"{Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes("""{"alg":"RS256","typ":"JWT"}"""))}.{parts[1]}.{parts[2]}";

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _tokenService.ValidateAsync(new ValidateTokenPayload(rewritten)));
    AssertInvalidToken<SecurityTokenSignatureKeyNotFoundException>(exception);
  }

  [Fact(DisplayName = "It should throw InvalidTokenException when the token has no signature.")]
  public async Task Given_UnsignedToken_When_Validate_Then_InvalidTokenException()
  {
    string header = Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes("""{"alg":"none","typ":"JWT"}"""));
    string payload = Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes("""{"sub":"user-42"}"""));

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _tokenService.ValidateAsync(new ValidateTokenPayload($"{header}.{payload}.")));
    AssertInvalidToken<SecurityTokenInvalidSignatureException>(exception);
  }

  [Fact(DisplayName = "It should throw InvalidTokenException when the token is signed with another secret.")]
  public async Task Given_WrongSecret_When_Validate_Then_InvalidTokenException()
  {
    CreatedToken created = await _tokenService.CreateAsync(new CreateTokenPayload
    {
      Subject = "user-42",
      Secret = _tokenManager.GenerateSecret(),
      LifetimeSeconds = 300
    });

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _tokenService.ValidateAsync(new ValidateTokenPayload(created.Token)));
    AssertInvalidToken<SecurityTokenSignatureKeyNotFoundException>(exception);
  }

  [Fact(DisplayName = "It should throw InvalidTokenException when the audience is incorrect.")]
  public async Task Given_WrongAudience_When_Validate_Then_InvalidTokenException()
  {
    CreatedToken created = await _tokenService.CreateAsync(new CreateTokenPayload
    {
      Subject = "user-42",
      Audience = "kraken",
      LifetimeSeconds = 300
    });

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _tokenService.ValidateAsync(new ValidateTokenPayload(created.Token) { Audience = "other" }));
    AssertInvalidToken<SecurityTokenInvalidAudienceException>(exception);
  }

  [Fact(DisplayName = "It should throw InvalidTokenException when the issuer is incorrect.")]
  public async Task Given_WrongIssuer_When_Validate_Then_InvalidTokenException()
  {
    CreatedToken created = await _tokenService.CreateAsync(new CreateTokenPayload
    {
      Subject = "user-42",
      Issuer = "kraken",
      LifetimeSeconds = 300
    });

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _tokenService.ValidateAsync(new ValidateTokenPayload(created.Token) { Issuer = "other" }));
    AssertInvalidToken<SecurityTokenInvalidIssuerException>(exception);
  }

  [Fact(DisplayName = "It should throw InvalidTokenException when the token is expired.")]
  public async Task Given_ExpiredToken_When_Validate_Then_InvalidTokenException()
  {
    string token = await CreateExpiredTokenAsync();

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _tokenService.ValidateAsync(new ValidateTokenPayload(token)));
    AssertInvalidToken<SecurityTokenExpiredException>(exception);
  }

  [Fact(DisplayName = "It should throw InvalidTokenException when the token is not yet valid.")]
  public async Task Given_NotYetValidToken_When_Validate_Then_InvalidTokenException()
  {
    string secret = Context.SigningKey.Value;
    RealmDto? realm = ((IApplicationContext)Context).Realm;
    string token = await _tokenManager.CreateAsync(
      new ClaimsIdentity([new Claim("sub", "user-42")]),
      secret,
      new CreateTokenOptions
      {
        Audience = TokenHelper.ResolveAudience(audience: null, realm, Context.BaseUrl),
        Issuer = TokenHelper.ResolveIssuer(issuer: null, realm, Context.BaseUrl),
        NotBefore = DateTime.UtcNow.AddMinutes(10),
        Expires = DateTime.UtcNow.AddMinutes(20)
      });

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _tokenService.ValidateAsync(new ValidateTokenPayload(token)));
    AssertInvalidToken<SecurityTokenNotYetValidException>(exception);
  }

  [Fact(DisplayName = "It should throw InvalidTokenException when the token type is incorrect.")]
  public async Task Given_WrongType_When_Validate_Then_InvalidTokenException()
  {
    CreatedToken created = await _tokenService.CreateAsync(new CreateTokenPayload
    {
      Subject = "user-42",
      Type = "at+jwt",
      LifetimeSeconds = 300
    });

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _tokenService.ValidateAsync(new ValidateTokenPayload(created.Token) { Type = "JWT" }));
    AssertInvalidToken<SecurityTokenInvalidTypeException>(exception);
  }

  [Fact(DisplayName = "It should purge tokens expired for more than one hour.")]
  public async Task Given_TokenExpiredOverOneHourAgo_When_Purge_Then_Deleted()
  {
    await _tokenBlacklist.BlacklistAsync(["expired"], DateTime.UtcNow.AddHours(-2));

    await _tokenBlacklist.PurgeAsync();

    Assert.Empty(await RemainingBlacklistedIdsAsync());
  }

  [Fact(DisplayName = "It should keep recently expired, unexpired, and non-expiring blacklisted tokens.")]
  public async Task Given_TokensWithinGracePeriod_When_Purge_Then_Kept()
  {
    await _tokenBlacklist.BlacklistAsync(["recent"], DateTime.UtcNow.AddMinutes(-30));
    await _tokenBlacklist.BlacklistAsync(["active"], DateTime.UtcNow.AddHours(1));
    await _tokenBlacklist.BlacklistAsync(["permanent"]);

    await _tokenBlacklist.PurgeAsync();

    Assert.Equal(["active", "permanent", "recent"], await RemainingBlacklistedIdsAsync());
  }

  [Fact(DisplayName = "It should purge only tokens past the one-hour threshold.")]
  public async Task Given_MixedTokens_When_Purge_Then_OnlyExpiredBeyondThresholdDeleted()
  {
    await _tokenBlacklist.BlacklistAsync(["old"], DateTime.UtcNow.AddHours(-3));
    await _tokenBlacklist.BlacklistAsync(["threshold"], DateTime.UtcNow.AddHours(-1).AddSeconds(-10));
    await _tokenBlacklist.BlacklistAsync(["inside"], DateTime.UtcNow.AddHours(-1).AddSeconds(10));
    await _tokenBlacklist.BlacklistAsync(["recent"], DateTime.UtcNow.AddMinutes(-10));
    await _tokenBlacklist.BlacklistAsync(["active"], DateTime.UtcNow.AddMinutes(10));
    await _tokenBlacklist.BlacklistAsync(["permanent"]);

    await _tokenBlacklist.PurgeAsync();

    Assert.Equal(["active", "inside", "permanent", "recent"], await RemainingBlacklistedIdsAsync());
  }

  [Fact(DisplayName = "It should succeed when purging an empty blacklist.")]
  public async Task Given_EmptyBlacklist_When_Purge_Then_NoError()
  {
    await _tokenBlacklist.PurgeAsync();

    Assert.Empty(await RemainingBlacklistedIdsAsync());
  }

  [Fact(DisplayName = "It should stop treating a recently expired token as blacklisted while keeping the row until purge.")]
  public async Task Given_RecentlyExpiredToken_When_GetBlacklisted_Then_NotReturnedAndRowKept()
  {
    await _tokenBlacklist.BlacklistAsync(["recent"], DateTime.UtcNow.AddMinutes(-30));

    IReadOnlyCollection<string> blacklisted = await _tokenBlacklist.GetBlacklistedAsync(["recent"]);

    Assert.Empty(blacklisted);
    Assert.Equal(["recent"], await RemainingBlacklistedIdsAsync());
  }

  [Fact(DisplayName = "It should validate a token from another realm when the original secret is supplied.")]
  public async Task Given_OtherRealm_When_ValidateWithSecret_Then_Validated()
  {
    string secret = Context.SigningKey.Value;
    RealmDto? realm = ((IApplicationContext)Context).Realm;
    CreatedToken created = await _tokenService.CreateAsync(new CreateTokenPayload
    {
      Subject = "user-42",
      LifetimeSeconds = 300
    });

    Realm otherRealm = await CreateRealmAsync("other");
    await UseRealmAsync(otherRealm);

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _tokenService.ValidateAsync(new ValidateTokenPayload(created.Token)));
    AssertInvalidToken<SecurityTokenSignatureKeyNotFoundException>(exception);

    ValidatedToken validated = await _tokenService.ValidateAsync(new ValidateTokenPayload(created.Token)
    {
      Audience = TokenHelper.ResolveAudience(audience: null, realm, Context.BaseUrl),
      Issuer = TokenHelper.ResolveIssuer(issuer: null, realm, Context.BaseUrl),
      Secret = secret
    });
    Assert.Equal("user-42", validated.Subject);
  }

  private async Task<string> CreateExpiredTokenAsync()
  {
    string secret = Context.SigningKey.Value;
    RealmDto? realm = ((IApplicationContext)Context).Realm;
    return await _tokenManager.CreateAsync(
      new ClaimsIdentity([new Claim("sub", "user-42")]),
      secret,
      new CreateTokenOptions
      {
        Audience = TokenHelper.ResolveAudience(audience: null, realm, Context.BaseUrl),
        Issuer = TokenHelper.ResolveIssuer(issuer: null, realm, Context.BaseUrl),
        IssuedAt = DateTime.UtcNow.AddMinutes(-20),
        NotBefore = DateTime.UtcNow.AddMinutes(-20),
        Expires = DateTime.UtcNow.AddMinutes(-10)
      });
  }

  private static void AssertInvalidToken<TInner>(InvalidTokenException exception) where TInner : Exception
  {
    Assert.Equal("The specified token is not valid.", exception.Message);
    Assert.IsType<TInner>(exception.InnerException);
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

  private async Task<string[]> RemainingBlacklistedIdsAsync()
  {
    return await _database.TokenBlacklist
      .AsNoTracking()
      .Select(x => x.TokenId)
      .OrderBy(x => x)
      .ToArrayAsync();
  }
}
