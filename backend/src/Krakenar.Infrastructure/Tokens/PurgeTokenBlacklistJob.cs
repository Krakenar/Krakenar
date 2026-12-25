using Krakenar.Core;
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
    using Activity? activity = KrakenarActivity.Start(nameof(PurgeTokenBlacklistJob));
    activity?.SetTag("krakenar.job.name", nameof(PurgeTokenBlacklistJob));

    try
    {
      await _tokenBlacklist.PurgeAsync(cancellationToken);
    }
    catch (Exception exception)
    {
      KrakenarActivity.Fail(activity, exception);
      throw;
    }
  }
}
