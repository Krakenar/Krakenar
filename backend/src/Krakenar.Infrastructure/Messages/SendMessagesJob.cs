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
    await _worker.ProcessAsync(cancellationToken);
  }
}
