using Krakenar;
using Krakenar.EntityFrameworkCore;
using Krakenar.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.EntityFrameworkCore.PostgreSQL;

[Trait(Traits.Category, Categories.Unit)]
public class PostgreSqlTimeoutTests
{
  [Fact(DisplayName = "AddKrakenarEntityFrameworkCorePostgreSQL: it should apply the finite command timeout.")]
  public void Given_DatabaseSettings_When_ResolvingContext_Then_CommandTimeoutConfigured()
  {
    DatabaseSettings settings = new()
    {
      CommandTimeoutSeconds = 30,
      ConnectionTimeoutSeconds = 15
    };

    ServiceCollection services = new();
    services.AddKrakenarEntityFrameworkCorePostgreSQL("Host=127.0.0.1;Database=Krakenar;Username=postgres;Password=postgres", settings);
    using ServiceProvider serviceProvider = services.BuildServiceProvider();
    using IServiceScope scope = serviceProvider.CreateScope();
    KrakenarContext context = scope.ServiceProvider.GetRequiredService<KrakenarContext>();

    Assert.Equal(30, context.Database.GetCommandTimeout());
  }

  [Fact(DisplayName = "AddKrakenarEntityFrameworkCorePostgreSQL: it should bind the command timeout from configuration.")]
  public void Given_ConfiguredTimeouts_When_ResolvingContext_Then_CommandTimeoutBound()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["ConnectionStrings:PostgreSQL"] = "Host=127.0.0.1;Database=Krakenar;Username=postgres;Password=postgres",
        ["Database:CommandTimeoutSeconds"] = "7",
        ["Database:ConnectionTimeoutSeconds"] = "3"
      })
      .Build();

    ServiceCollection services = new();
    services.AddKrakenarEntityFrameworkCorePostgreSQL(configuration);
    using ServiceProvider serviceProvider = services.BuildServiceProvider();
    using IServiceScope scope = serviceProvider.CreateScope();
    KrakenarContext context = scope.ServiceProvider.GetRequiredService<KrakenarContext>();

    Assert.Equal(7, context.Database.GetCommandTimeout());
  }

  [Fact(DisplayName = "CanConnectAsync: it should fail fast when PostgreSQL does not answer.")]
  public async Task Given_SilentDatabase_When_CanConnectAsync_Then_FailsWithinTimeout()
  {
    await using SilentTcpServer server = SilentTcpServer.Start();
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["ConnectionStrings:PostgreSQL"] = $"Host=127.0.0.1;Port={server.Port};Database=Krakenar;Username=postgres;Password=postgres",
        ["Database:ConnectionTimeoutSeconds"] = "1",
        ["Database:CommandTimeoutSeconds"] = "1"
      })
      .Build();

    ServiceCollection services = new();
    services.AddKrakenarEntityFrameworkCorePostgreSQL(configuration);
    using ServiceProvider serviceProvider = services.BuildServiceProvider();
    using IServiceScope scope = serviceProvider.CreateScope();
    KrakenarContext context = scope.ServiceProvider.GetRequiredService<KrakenarContext>();

    long started = Stopwatch.GetTimestamp();
    bool connected;
    try
    {
      connected = await context.Database.CanConnectAsync();
    }
    catch (Exception)
    {
      connected = false;
    }
    TimeSpan elapsed = Stopwatch.GetElapsedTime(started);

    Assert.False(connected);
    Assert.True(elapsed < TimeSpan.FromSeconds(10), $"The silent database timed out after {elapsed}.");
  }
}
