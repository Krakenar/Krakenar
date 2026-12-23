using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Krakenar.Infrastructure.Messages;

internal sealed class SendMessagesBackgroundService : BackgroundService
{
  private readonly ILogger<SendMessagesBackgroundService> _logger;
  private readonly IServiceScopeFactory _serviceScopeFactory;

  public SendMessagesBackgroundService(ILogger<SendMessagesBackgroundService> logger, IServiceScopeFactory serviceScopeFactory)
  {
    _logger = logger;
    _serviceScopeFactory = serviceScopeFactory;
  }

  protected override async Task ExecuteAsync(CancellationToken cancellationToken)
  {
    while (!cancellationToken.IsCancellationRequested)
    {
      try
      {
        using IServiceScope scope = _serviceScopeFactory.CreateScope();
        IMessageWorker worker = scope.ServiceProvider.GetRequiredService<IMessageWorker>();
        await worker.ProcessAsync(cancellationToken);
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
        break;
      }
      catch (Exception exception)
      {
        _logger.LogError(exception, "An exception occurred while processing messages.");
      }

      await Task.Delay(5 * 1000, cancellationToken); // TODO(fpion): Quartz
    }
  }
}
