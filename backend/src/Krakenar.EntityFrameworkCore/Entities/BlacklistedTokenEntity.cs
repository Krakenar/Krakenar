using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class BlacklistedTokenEntity
{
  public int BlacklistedTokenId { get; private set; }

  public string TokenId { get; private set; } = string.Empty;

  public DateTime? ExpiresOn { get; private set; }

  public BlacklistedTokenEntity(string tokenId, DateTime? expiresOn = null)
  {
    TokenId = tokenId;

    Update(expiresOn);
  }

  private BlacklistedTokenEntity()
  {
  }

  public void Update(DateTime? expiresOn)
  {
    ExpiresOn = expiresOn?.AsUniversalTime();
  }

  public override bool Equals(object? obj) => obj is BlacklistedTokenEntity blacklisted && blacklisted.TokenId == TokenId;
  public override int GetHashCode() => TokenId.GetHashCode();
  public override string ToString() => $"{base.ToString()} (TokenId={TokenId})";
}
