using Krakenar.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Krakenar.EntityFrameworkCore.PostgreSQL;

public sealed class PostgresReadyHealthCheck : IHealthCheck
{
  private readonly DatabaseSettings _databaseSettings;
  private readonly IServiceScopeFactory _serviceScopeFactory;

  public PostgresReadyHealthCheck(DatabaseSettings databaseSettings, IServiceScopeFactory serviceScopeFactory)
  {
    _databaseSettings = databaseSettings;
    _serviceScopeFactory = serviceScopeFactory;
  }

  public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
  {
    TimeSpan timeout = TimeSpan.FromSeconds(_databaseSettings.ConnectionTimeoutSeconds);
    AsyncServiceScope scope = _serviceScopeFactory.CreateAsyncScope();
    KrakenarContext krakenar = scope.ServiceProvider.GetRequiredService<KrakenarContext>();
    Task<bool> connectTask = krakenar.Database.CanConnectAsync(CancellationToken.None);

    try
    {
      bool connected = await connectTask.WaitAsync(timeout, cancellationToken);
      await scope.DisposeAsync();
      return connected ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
    }
    catch (TimeoutException)
    {
      _ = DisposeWhenCompletedAsync(scope, connectTask);
      return HealthCheckResult.Unhealthy();
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
      _ = DisposeWhenCompletedAsync(scope, connectTask);
      throw;
    }
    catch (Exception)
    {
      await DisposeWhenCompletedAsync(scope, connectTask);
      return HealthCheckResult.Unhealthy();
    }
  }

  private static async Task DisposeWhenCompletedAsync(AsyncServiceScope scope, Task connectTask)
  {
    try
    {
      await connectTask.ConfigureAwait(false);
    }
    catch (Exception)
    {
    }

    try
    {
      await scope.DisposeAsync().ConfigureAwait(false);
    }
    catch (Exception)
    {
    }
  }
}
