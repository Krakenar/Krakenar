using Krakenar.Core.Tokens;
using Logitar.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using Moq;

namespace Krakenar.Infrastructure.Tokens;

[Trait(Traits.Category, Categories.Unit)]
public class TokenManagerTests
{
  private readonly Mock<ITokenBlacklist> _blacklist = new();
  private readonly TokenManager _manager;
  private readonly string _secret = new('s', SigningKey.MinimumLength);
  private readonly CancellationToken _cancellationToken;

  public TokenManagerTests()
  {
    _cancellationToken = default;
    _manager = new TokenManager(_blacklist.Object);
  }

  [Fact(DisplayName = "CreateAsync/ValidateAsync: it should round-trip claims with matching secret.")]
  public async Task Given_ValidToken_When_CreateThenValidate_Then_ClaimsReturned()
  {
    ClaimsIdentity subject = new([
      new Claim(Rfc7519ClaimNames.Subject, "user-1"),
      new Claim("role", "admin")
    ]);

    string token = await _manager.CreateAsync(subject, _secret, _cancellationToken);

    ClaimsPrincipal principal = await _manager.ValidateAsync(token, _secret, _cancellationToken);

    Assert.Equal("user-1", principal.FindFirst(Rfc7519ClaimNames.Subject)?.Value);
    Assert.Equal("admin", principal.FindFirst("role")?.Value);
    _blacklist.Verify(x => x.GetBlacklistedAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "CreateAsync: it should honor audience, issuer, and lifetime options.")]
  public async Task Given_CreateOptions_When_CreateThenValidate_Then_OptionsEnforced()
  {
    CreateTokenOptions createOptions = new()
    {
      Audience = "krakenar-api",
      Issuer = "krakenar",
      Expires = DateTime.UtcNow.AddMinutes(30),
      Type = "at+jwt"
    };
    ClaimsIdentity subject = new([new Claim(Rfc7519ClaimNames.Subject, "user-2")]);

    string token = await _manager.CreateAsync(subject, _secret, createOptions, _cancellationToken);

    ClaimsPrincipal principal = await _manager.ValidateAsync(token, _secret, new ValidateTokenOptions
    {
      ValidAudiences = ["krakenar-api"],
      ValidIssuers = ["krakenar"],
      ValidTypes = ["at+jwt"]
    }, _cancellationToken);

    Assert.Equal("user-2", principal.FindFirst(Rfc7519ClaimNames.Subject)?.Value);
  }

  [Fact(DisplayName = "ValidateAsync: it should throw InvalidTokenException when the token is malformed.")]
  public async Task Given_MalformedToken_When_Validate_Then_InvalidTokenException()
  {
    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _manager.ValidateAsync("not-a-jwt", _secret, _cancellationToken));
    AssertInvalidToken<SecurityTokenMalformedException>(exception);
  }

  [Fact(DisplayName = "ValidateAsync: it should throw InvalidTokenException when the token is well formed but the algorithm is incorrect.")]
  public async Task Given_IncorrectAlgorithm_When_Validate_Then_InvalidTokenException()
  {
    string token = await CreateTokenAsync();
    string rewritten = RewriteHeader(token, """{"alg":"RS256","typ":"JWT"}""");

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _manager.ValidateAsync(rewritten, _secret, _cancellationToken));
    AssertInvalidToken<SecurityTokenSignatureKeyNotFoundException>(exception);
  }

  [Fact(DisplayName = "ValidateAsync: it should throw InvalidTokenException when the token has no signature.")]
  public async Task Given_UnsignedToken_When_Validate_Then_InvalidTokenException()
  {
    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _manager.ValidateAsync(CreateUnsignedToken(), _secret, _cancellationToken));
    AssertInvalidToken<SecurityTokenInvalidSignatureException>(exception);
  }

  [Fact(DisplayName = "ValidateAsync: it should throw InvalidTokenException when the signing secret does not match.")]
  public async Task Given_WrongSecret_When_Validate_Then_InvalidTokenException()
  {
    string token = await CreateTokenAsync();

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _manager.ValidateAsync(token, new string('x', SigningKey.MinimumLength), _cancellationToken));
    AssertInvalidToken<SecurityTokenSignatureKeyNotFoundException>(exception);
  }

  [Fact(DisplayName = "ValidateAsync: it should throw InvalidTokenException when the audience is incorrect.")]
  public async Task Given_WrongAudience_When_Validate_Then_InvalidTokenException()
  {
    string token = await _manager.CreateAsync(CreateSubject(), _secret, new CreateTokenOptions { Audience = "krakenar-api" }, _cancellationToken);

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _manager.ValidateAsync(token, _secret, new ValidateTokenOptions { ValidAudiences = ["other-api"] }, _cancellationToken));
    AssertInvalidToken<SecurityTokenInvalidAudienceException>(exception);
  }

  [Fact(DisplayName = "ValidateAsync: it should throw InvalidTokenException when the required audience is missing.")]
  public async Task Given_MissingAudience_When_Validate_Then_InvalidTokenException()
  {
    string token = await CreateTokenAsync();

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _manager.ValidateAsync(token, _secret, new ValidateTokenOptions { ValidAudiences = ["krakenar-api"] }, _cancellationToken));
    AssertInvalidToken<SecurityTokenInvalidAudienceException>(exception);
  }

  [Fact(DisplayName = "ValidateAsync: it should throw InvalidTokenException when the issuer is incorrect.")]
  public async Task Given_WrongIssuer_When_Validate_Then_InvalidTokenException()
  {
    string token = await _manager.CreateAsync(CreateSubject(), _secret, new CreateTokenOptions { Issuer = "krakenar" }, _cancellationToken);

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _manager.ValidateAsync(token, _secret, new ValidateTokenOptions { ValidIssuers = ["other-issuer"] }, _cancellationToken));
    AssertInvalidToken<SecurityTokenInvalidIssuerException>(exception);
  }

  [Fact(DisplayName = "ValidateAsync: it should throw InvalidTokenException when the required issuer is missing.")]
  public async Task Given_MissingIssuer_When_Validate_Then_InvalidTokenException()
  {
    string token = await CreateTokenAsync();

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _manager.ValidateAsync(token, _secret, new ValidateTokenOptions { ValidIssuers = ["krakenar"] }, _cancellationToken));
    AssertInvalidToken<SecurityTokenInvalidIssuerException>(exception);
  }

  [Fact(DisplayName = "ValidateAsync: it should throw InvalidTokenException when the token is expired.")]
  public async Task Given_ExpiredToken_When_Validate_Then_InvalidTokenException()
  {
    string token = await _manager.CreateAsync(CreateSubject(), _secret, new CreateTokenOptions
    {
      IssuedAt = DateTime.UtcNow.AddMinutes(-20),
      NotBefore = DateTime.UtcNow.AddMinutes(-20),
      Expires = DateTime.UtcNow.AddMinutes(-10)
    }, _cancellationToken);

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _manager.ValidateAsync(token, _secret, _cancellationToken));
    AssertInvalidToken<SecurityTokenExpiredException>(exception);
  }

  [Fact(DisplayName = "ValidateAsync: it should throw InvalidTokenException when the token is not yet valid.")]
  public async Task Given_NotYetValidToken_When_Validate_Then_InvalidTokenException()
  {
    string token = await _manager.CreateAsync(CreateSubject(), _secret, new CreateTokenOptions
    {
      NotBefore = DateTime.UtcNow.AddMinutes(10),
      Expires = DateTime.UtcNow.AddMinutes(20)
    }, _cancellationToken);

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _manager.ValidateAsync(token, _secret, _cancellationToken));
    AssertInvalidToken<SecurityTokenNotYetValidException>(exception);
  }

  [Fact(DisplayName = "ValidateAsync: it should throw InvalidTokenException when the token type is incorrect.")]
  public async Task Given_WrongType_When_Validate_Then_InvalidTokenException()
  {
    string token = await _manager.CreateAsync(CreateSubject(), _secret, new CreateTokenOptions { Type = "at+jwt" }, _cancellationToken);

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _manager.ValidateAsync(token, _secret, new ValidateTokenOptions { ValidTypes = ["JWT"] }, _cancellationToken));
    AssertInvalidToken<SecurityTokenInvalidTypeException>(exception);
  }

  [Fact(DisplayName = "ValidateAsync: it should throw InvalidTokenException when the payload was tampered.")]
  public async Task Given_TamperedPayload_When_Validate_Then_InvalidTokenException()
  {
    string token = await CreateTokenAsync();
    string[] parts = token.Split('.');
    string tampered = $"{parts[0]}.{Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes("""{"sub":"hacked"}"""))}.{parts[2]}";

    InvalidTokenException exception = await Assert.ThrowsAsync<InvalidTokenException>(
      () => _manager.ValidateAsync(tampered, _secret, _cancellationToken));
    AssertInvalidToken<SecurityTokenSignatureKeyNotFoundException>(exception);
  }

  [Fact(DisplayName = "ValidateAsync: it should throw ArgumentNullException when the token is empty.")]
  public async Task Given_EmptyToken_When_Validate_Then_ArgumentNullException()
  {
    await Assert.ThrowsAsync<ArgumentNullException>(() => _manager.ValidateAsync(string.Empty, _secret, _cancellationToken));
  }

  [Fact(DisplayName = "ValidateAsync: it should throw SecurityTokenBlacklistedException when a jti is blacklisted.")]
  public async Task Given_BlacklistedJti_When_Validate_Then_SecurityTokenBlacklistedException()
  {
    string jti = Guid.NewGuid().ToString();
    ClaimsIdentity subject = new([
      new Claim(Rfc7519ClaimNames.Subject, "user-3"),
      new Claim(Rfc7519ClaimNames.TokenId, jti)
    ]);
    string token = await _manager.CreateAsync(subject, _secret, _cancellationToken);

    _blacklist.Setup(x => x.GetBlacklistedAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync([jti]);

    SecurityTokenBlacklistedException exception = await Assert.ThrowsAsync<SecurityTokenBlacklistedException>(
      () => _manager.ValidateAsync(token, _secret, _cancellationToken));

    IEnumerable<string> blacklistedIds = Assert.IsAssignableFrom<IEnumerable<string>>(exception.Data["BlacklistedIds"]);
    Assert.Contains(jti, blacklistedIds);
    _blacklist.Verify(x => x.BlacklistAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "ValidateAsync: it should blacklist token ids when Consume is true.")]
  public async Task Given_ConsumeTrue_When_Validate_Then_TokenIdsBlacklisted()
  {
    string jti = Guid.NewGuid().ToString();
    ClaimsIdentity subject = new([
      new Claim(Rfc7519ClaimNames.Subject, "user-4"),
      new Claim(Rfc7519ClaimNames.TokenId, jti)
    ]);
    string token = await _manager.CreateAsync(subject, _secret, new CreateTokenOptions
    {
      Expires = DateTime.UtcNow.AddHours(1)
    }, _cancellationToken);

    _blacklist.Setup(x => x.GetBlacklistedAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
      .ReturnsAsync([]);

    ClaimsPrincipal principal = await _manager.ValidateAsync(token, _secret, new ValidateTokenOptions { Consume = true }, _cancellationToken);

    Assert.Equal("user-4", principal.FindFirst(Rfc7519ClaimNames.Subject)?.Value);
    _blacklist.Verify(
      x => x.BlacklistAsync(
        It.Is<IEnumerable<string>>(ids => ids.Contains(jti)),
        It.IsAny<DateTime?>(),
        It.IsAny<CancellationToken>()),
      Times.Once);
  }

  [Fact(DisplayName = "GenerateSecret: it should return a secret at least SigningKey.MinimumLength characters.")]
  public void Given_Manager_When_GenerateSecret_Then_MinimumLengthSatisfied()
  {
    string secret = _manager.GenerateSecret();

    Assert.True(secret.Length >= SigningKey.MinimumLength);
  }

  private Task<string> CreateTokenAsync()
  {
    return _manager.CreateAsync(CreateSubject(), _secret, _cancellationToken);
  }

  private static ClaimsIdentity CreateSubject() => new([new Claim(Rfc7519ClaimNames.Subject, "user-1")]);

  private static void AssertInvalidToken<TInner>(InvalidTokenException exception) where TInner : Exception
  {
    Assert.Equal("The specified token is not valid.", exception.Message);
    Assert.IsType<TInner>(exception.InnerException);
  }

  private static string RewriteHeader(string token, string headerJson)
  {
    string[] parts = token.Split('.');
    return $"{Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes(headerJson))}.{parts[1]}.{parts[2]}";
  }

  private static string CreateUnsignedToken()
  {
    string header = Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes("""{"alg":"none","typ":"JWT"}"""));
    string payload = Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes("""{"sub":"user-1"}"""));
    return $"{header}.{payload}.";
  }
}
