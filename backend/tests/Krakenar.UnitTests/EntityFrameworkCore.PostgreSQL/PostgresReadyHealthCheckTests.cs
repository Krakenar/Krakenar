using Krakenar.EntityFrameworkCore;
using Krakenar.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Krakenar.EntityFrameworkCore.PostgreSQL;

[Trait(Traits.Category, Categories.Unit)]
public class PostgresReadyHealthCheckTests
{
  [Fact(DisplayName = "CheckHealthAsync: it should be unhealthy when PostgreSQL is unreachable.")]
  public async Task Given_UnreachableDatabase_When_CheckHealthAsync_Then_Unhealthy()
  {
    using ServiceProvider serviceProvider = CreateServiceProvider(
      "Host=127.0.0.1;Port=1;Database=Krakenar;Username=postgres;Password=postgres",
      connectionTimeoutSeconds: 1);
    PostgresReadyHealthCheck check = CreateCheck(serviceProvider);

    HealthCheckResult result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

    Assert.Equal(HealthStatus.Unhealthy, result.Status);
  }

  [Fact(DisplayName = "CheckHealthAsync: it should be unhealthy within the connection timeout when PostgreSQL does not answer.")]
  public async Task Given_SilentDatabase_When_CheckHealthAsync_Then_UnhealthyWithinTimeout()
  {
    await using SilentTcpServer server = SilentTcpServer.Start();
    using ServiceProvider serviceProvider = CreateServiceProvider(
      $"Host=127.0.0.1;Port={server.Port};Database=Krakenar;Username=postgres;Password=postgres",
      connectionTimeoutSeconds: 1);
    PostgresReadyHealthCheck check = CreateCheck(serviceProvider);

    long started = Stopwatch.GetTimestamp();
    HealthCheckResult result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);
    TimeSpan elapsed = Stopwatch.GetElapsedTime(started);

    Assert.Equal(HealthStatus.Unhealthy, result.Status);
    Assert.True(elapsed < TimeSpan.FromSeconds(10), $"The silent database timed out after {elapsed}.");
  }

  private static ServiceProvider CreateServiceProvider(string connectionString, int connectionTimeoutSeconds)
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["ConnectionStrings:PostgreSQL"] = connectionString,
        ["Database:ConnectionTimeoutSeconds"] = connectionTimeoutSeconds.ToString("D", CultureInfo.InvariantCulture),
        ["Database:CommandTimeoutSeconds"] = connectionTimeoutSeconds.ToString("D", CultureInfo.InvariantCulture)
      })
      .Build();

    ServiceCollection services = new();
    services.AddSingleton(DatabaseSettings.Initialize(configuration));
    services.AddKrakenarEntityFrameworkCorePostgreSQL(configuration);
    return services.BuildServiceProvider();
  }

  private static PostgresReadyHealthCheck CreateCheck(IServiceProvider serviceProvider)
  {
    DatabaseSettings settings = serviceProvider.GetRequiredService<DatabaseSettings>();
    IServiceScopeFactory serviceScopeFactory = serviceProvider.GetRequiredService<IServiceScopeFactory>();
    return new PostgresReadyHealthCheck(settings, serviceScopeFactory);
  }
}
