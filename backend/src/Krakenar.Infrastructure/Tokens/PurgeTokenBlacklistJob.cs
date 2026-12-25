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
    using Activity? activity = KrakenarActivitySource.Instance.StartActivity(nameof(PurgeTokenBlacklistJob));
    activity?.SetTag("krakenar.job.name", nameof(PurgeTokenBlacklistJob));

    try
    {
      await _tokenBlacklist.PurgeAsync(cancellationToken);
    }
    catch (Exception exception)
    {
      if (activity is not null)
      {
        activity.SetStatus(ActivityStatusCode.Error, exception.Message);
        activity.AddException(exception);
      }
      throw;
    }
  }
}
