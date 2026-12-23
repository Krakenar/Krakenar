using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Tokens;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Tokens;

internal sealed class TokenBlacklist : ITokenBlacklist
{
  private readonly KrakenarContext _database;

  public TokenBlacklist(KrakenarContext database)
  {
    _database = database;
  }

  public async Task BlacklistAsync(IEnumerable<string> tokenIds, CancellationToken cancellationToken)
  {
    await BlacklistAsync(tokenIds, expiresOn: null, cancellationToken);
  }
  public async Task BlacklistAsync(IEnumerable<string> tokenIds, DateTime? expiresOn, CancellationToken cancellationToken)
  {
    HashSet<string> tokenIdSet = tokenIds.ToHashSet();

    Dictionary<string, BlacklistedTokenEntity> tokens = await _database.TokenBlacklist
      .Where(x => tokenIdSet.Contains(x.TokenId))
      .ToDictionaryAsync(x => x.TokenId, x => x, cancellationToken);

    foreach (string tokenId in tokenIds)
    {
      if (tokens.TryGetValue(tokenId, out BlacklistedTokenEntity? token))
      {
        token.Update(expiresOn);
      }
      else
      {
        token = new BlacklistedTokenEntity(tokenId, expiresOn);
        tokens[tokenId] = token;
        _database.TokenBlacklist.Add(token);
      }
    }

    await _database.SaveChangesAsync(cancellationToken);
  }

  public async Task<IReadOnlyCollection<string>> GetBlacklistedAsync(IEnumerable<string> tokenIds, CancellationToken cancellationToken)
  {
    DateTime now = DateTime.UtcNow;
    HashSet<string> tokenIdSet = tokenIds.ToHashSet();

    string[] blacklistedTokenIds = await _database.TokenBlacklist
      .Where(x => tokenIdSet.Contains(x.TokenId) && (x.ExpiresOn == null || x.ExpiresOn > now))
      .Select(x => x.TokenId)
      .ToArrayAsync(cancellationToken);

    return blacklistedTokenIds;
  }

  public async Task PurgeAsync(CancellationToken cancellationToken)
  {
    DateTime threshold = DateTime.UtcNow.AddHours(-1); // NOTE(fpion): threshold is 1h after expiration to account for clock skews.
    await _database.TokenBlacklist.Where(x => x.ExpiresOn != null && x.ExpiresOn <= threshold).ExecuteDeleteAsync(cancellationToken);
  }
}
