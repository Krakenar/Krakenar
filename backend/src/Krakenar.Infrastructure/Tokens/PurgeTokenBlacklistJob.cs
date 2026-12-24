using Quartz;

namespace Krakenar.Infrastructure.Tokens;

[DisallowConcurrentExecution]
internal sealed class PurgeTokenBlacklistJob : IJob
{
  private readonly ITokenBlacklist _tokenBlacklist;

  public PurgeTokenBlacklistJob(ITokenBlacklist tokenBlacklist)
  {
    _tokenBlacklist = tokenBlacklist;
  }

  public async ValueTask Execute(IJobExecutionContext _, CancellationToken cancellationToken)
  {
    await _tokenBlacklist.PurgeAsync(cancellationToken);
  }
}
