using Krakenar.Core;
using Krakenar.Core.Cqrs;
using Krakenar.EntityFrameworkCore.PostgreSQL;
using Krakenar.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.EntityFrameworkCore;

[Trait(Traits.Category, Categories.Integration)]
public class MigrateDatabaseIntegrationTests : IntegrationTests
{
  private const string LatestMigration = "20261231040341_Krakenar_3_0_0";

  private readonly CommandBus _commandBus;
  private readonly KrakenarContext _krakenar;

  public MigrateDatabaseIntegrationTests()
  {
    _commandBus = new CommandBus(ServiceProvider);
    _krakenar = ServiceProvider.GetRequiredService<KrakenarContext>();
  }

  public override async Task InitializeAsync()
  {
    await _krakenar.Database.EnsureDeletedAsync();
  }

  [Fact(DisplayName = "It should apply pending migrations when Migrate is true.")]
  public async Task Given_EmptyDatabase_When_MigrateTrue_Then_SchemaApplied()
  {
    await _commandBus.ExecuteAsync(new MigrateDatabaseCommand(), cancellationToken: default);

    Assert.Empty(await _krakenar.Database.GetPendingMigrationsAsync());
    Assert.Contains(LatestMigration, await _krakenar.Database.GetAppliedMigrationsAsync());
  }

  [Fact(DisplayName = "It should succeed without changing the schema when Migrate is true and the database is already current.")]
  public async Task Given_CurrentSchema_When_MigrateTrue_Then_RemainsCurrent()
  {
    await _commandBus.ExecuteAsync(new MigrateDatabaseCommand(), cancellationToken: default);

    await _commandBus.ExecuteAsync(new MigrateDatabaseCommand(), cancellationToken: default);

    Assert.Empty(await _krakenar.Database.GetPendingMigrationsAsync());
  }

  [Fact(DisplayName = "It should succeed when Migrate is false and no migration is pending.")]
  public async Task Given_CurrentSchema_When_MigrateFalse_Then_Succeeds()
  {
    await _commandBus.ExecuteAsync(new MigrateDatabaseCommand(), cancellationToken: default);

    await ExecuteMigrateAsync(migrate: false);

    Assert.Empty(await _krakenar.Database.GetPendingMigrationsAsync());
  }

  [Fact(DisplayName = "It should throw DatabaseMigrationsPendingException when Migrate is false and the database is empty.")]
  public async Task Given_EmptyDatabase_When_MigrateFalse_Then_ThrowsPending()
  {
    DatabaseMigrationsPendingException exception = await Assert.ThrowsAsync<DatabaseMigrationsPendingException>(
      () => ExecuteMigrateAsync(migrate: false));

    IEnumerable<string> pending = Assert.IsAssignableFrom<IEnumerable<string>>(exception.Data["PendingMigrations"]);
    Assert.Contains(LatestMigration, pending);
    Assert.Empty(await _krakenar.Database.GetAppliedMigrationsAsync());
  }

  [Fact(DisplayName = "It should throw DatabaseMigrationsPendingException when Migrate is false and a migration is pending.")]
  public async Task Given_PendingMigration_When_MigrateFalse_Then_ThrowsPending()
  {
    await _commandBus.ExecuteAsync(new MigrateDatabaseCommand(), cancellationToken: default);
    await _krakenar.Database.ExecuteSqlRawAsync(
      """DELETE FROM "__EFMigrationsHistory" WHERE "MigrationId" = {0}""",
      LatestMigration);

    DatabaseMigrationsPendingException exception = await Assert.ThrowsAsync<DatabaseMigrationsPendingException>(
      () => ExecuteMigrateAsync(migrate: false));

    IEnumerable<string> pending = Assert.IsAssignableFrom<IEnumerable<string>>(exception.Data["PendingMigrations"]);
    Assert.Equal(LatestMigration, Assert.Single(pending));
  }

  private async Task ExecuteMigrateAsync(bool migrate)
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddConfiguration(Configuration)
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Database:Migrate"] = migrate.ToString()
      })
      .Build();

    ServiceCollection services = new();
    services.AddSingleton(configuration);
    services.AddLogging();
    services.AddKrakenarCore();
    services.AddKrakenarInfrastructure();
    services.AddKrakenarEntityFrameworkCore();
    string connectionString = Configuration.GetConnectionString("PostgreSQL")
      ?? throw new InvalidOperationException("The PostgreSQL connection string was not found.");
    services.AddKrakenarEntityFrameworkCorePostgreSQL(connectionString.Replace("{Database}", GetType().Name), DatabaseSettings.Initialize(configuration));
    services.AddSingleton<IApplicationContext>(Context);

    await using ServiceProvider provider = services.BuildServiceProvider();
    CommandBus commandBus = new(provider);
    await commandBus.ExecuteAsync(new MigrateDatabaseCommand(), cancellationToken: default);
  }
}
