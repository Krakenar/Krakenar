namespace Krakenar.Core.Tokens;

public sealed class SecurityTokenBlacklistedException : UnauthorizedException
{
  public SecurityTokenBlacklistedException(IEnumerable<string> blacklistedIds)
    : base("The security token is blacklisted.")
  {
    Data["BlacklistedIds"] = blacklistedIds.Where(id => !string.IsNullOrWhiteSpace(id)).Select(id => id.Trim()).Distinct().OrderBy(id => id);
  }
}
