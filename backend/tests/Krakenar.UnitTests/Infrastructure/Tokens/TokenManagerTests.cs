using Krakenar.Core.Tokens;
using Krakenar.Infrastructure.Tokens;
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
  private readonly CancellationToken _cancellationToken = default;

  public TokenManagerTests()
  {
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

  [Fact(DisplayName = "ValidateAsync: it should throw when the signing secret does not match.")]
  public async Task Given_WrongSecret_When_Validate_Then_SecurityTokenException()
  {
    string token = await _manager.CreateAsync(new ClaimsIdentity([new Claim("sub", "x")]), _secret, _cancellationToken);

    await Assert.ThrowsAnyAsync<SecurityTokenException>(
      () => _manager.ValidateAsync(token, new string('x', SigningKey.MinimumLength), _cancellationToken));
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
}
