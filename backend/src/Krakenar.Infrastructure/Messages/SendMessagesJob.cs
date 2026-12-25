using Krakenar.Core;
using Quartz;

namespace Krakenar.Infrastructure.Messages;

[DisallowConcurrentExecution]
internal sealed class SendMessagesJob : IJob
{
  private readonly IMessageWorker _worker;

  public SendMessagesJob(IMessageWorker worker)
  {
    _worker = worker;
  }

  public async ValueTask Execute(IJobExecutionContext _, CancellationToken cancellationToken)
  {
    using Activity? activity = KrakenarActivity.Start(nameof(SendMessagesJob));
    activity?.SetTag("krakenar.job.name", nameof(SendMessagesJob));

    try
    {
      await _worker.ProcessAsync(cancellationToken);
    }
    catch (Exception exception)
    {
      KrakenarActivity.Fail(activity, exception);
      throw;
    }
  }
}
