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
    await _worker.PublishAsync(cancellationToken);
  }
}
