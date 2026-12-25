using Krakenar.Core;
using Quartz;

namespace Krakenar.Infrastructure.Events;

[DisallowConcurrentExecution]
internal sealed class PublishOutboxEventsJob : IJob
{
  private readonly IOutboxWorker _worker;

  public PublishOutboxEventsJob(IOutboxWorker worker)
  {
    _worker = worker;
  }

  public async ValueTask Execute(IJobExecutionContext _, CancellationToken cancellationToken)
  {
    using Activity? activity = KrakenarActivitySource.Instance.StartActivity(nameof(PublishOutboxEventsJob));
    activity?.SetTag("krakenar.job.name", nameof(PublishOutboxEventsJob));

    try
    {
      await _worker.PublishAsync(cancellationToken);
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
