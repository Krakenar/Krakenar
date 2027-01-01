using Krakenar.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Krakenar.EntityFrameworkCore.PostgreSQL;

[Trait(Traits.Category, Categories.Integration)]
public class PostgresReadyHealthCheckIntegrationTests : IntegrationTests
{
  [Fact(DisplayName = "It should report healthy when PostgreSQL accepts a connection.")]
  public async Task Given_PostgreSQL_When_CheckHealthAsync_Then_Healthy()
  {
    DatabaseSettings settings = ServiceProvider.GetRequiredService<DatabaseSettings>();
    IServiceScopeFactory serviceScopeFactory = ServiceProvider.GetRequiredService<IServiceScopeFactory>();
    PostgresReadyHealthCheck check = new(settings, serviceScopeFactory);

    HealthCheckResult result = await check.CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

    Assert.Equal(HealthStatus.Healthy, result.Status);
  }
}
