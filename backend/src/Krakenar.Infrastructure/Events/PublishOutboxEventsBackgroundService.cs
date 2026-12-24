using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Krakenar.Infrastructure.Events;

internal sealed class PublishOutboxEventsBackgroundService : BackgroundService
{
  private readonly ILogger<PublishOutboxEventsBackgroundService> _logger;
  private readonly IServiceScopeFactory _serviceScopeFactory;

  public PublishOutboxEventsBackgroundService(ILogger<PublishOutboxEventsBackgroundService> logger, IServiceScopeFactory serviceScopeFactory)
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
        IOutboxWorker worker = scope.ServiceProvider.GetRequiredService<IOutboxWorker>();
        await worker.PublishAsync(cancellationToken);
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
        break;
      }
      catch (Exception exception)
      {
        _logger.LogError(exception, "An exception occurred while publishing outbox events.");
      }

      await Task.Delay(1 * 1000, cancellationToken); // TODO(fpion): Quartz
    }
  }
}
