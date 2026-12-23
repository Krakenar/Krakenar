using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Krakenar.Infrastructure.Tokens;

internal sealed class PurgeTokenBlacklistBackgroundService : BackgroundService
{
  private readonly ILogger<PurgeTokenBlacklistBackgroundService> _logger;
  private readonly IServiceScopeFactory _serviceScopeFactory;

  public PurgeTokenBlacklistBackgroundService(ILogger<PurgeTokenBlacklistBackgroundService> logger, IServiceScopeFactory serviceScopeFactory)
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
        ITokenBlacklist blacklist = scope.ServiceProvider.GetRequiredService<ITokenBlacklist>();
        await blacklist.PurgeAsync(cancellationToken);
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
        break;
      }
      catch (Exception exception)
      {
        _logger.LogError(exception, "An exception occurred while purging the token blacklist.");
      }

      await Task.Delay(60 * 60 * 1000, cancellationToken); // TODO(fpion): Quartz
    }
  }
}
