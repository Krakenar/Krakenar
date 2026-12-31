using Krakenar.Core.Cqrs;
using Krakenar.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.EntityFrameworkCore;

[Trait(Traits.Category, Categories.Integration)]
public class MigrateDatabaseIntegrationTests : IntegrationTests
{
  private const string LatestMigration = "20261231040341_Krakenar_3_0_0";

  private readonly ICommandBus _commandBus;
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
    await _commandBus.ExecuteAsync(new MigrateDatabaseCommand(Migrate: true));

    Assert.Empty(await _krakenar.Database.GetPendingMigrationsAsync());
    Assert.Contains(LatestMigration, await _krakenar.Database.GetAppliedMigrationsAsync());
  }

  [Fact(DisplayName = "It should succeed without changing the schema when Migrate is true and the database is already current.")]
  public async Task Given_CurrentSchema_When_MigrateTrue_Then_RemainsCurrent()
  {
    await _commandBus.ExecuteAsync(new MigrateDatabaseCommand(Migrate: true));

    await _commandBus.ExecuteAsync(new MigrateDatabaseCommand(Migrate: true));

    Assert.Empty(await _krakenar.Database.GetPendingMigrationsAsync());
  }

  [Fact(DisplayName = "It should succeed when Migrate is false and no migration is pending.")]
  public async Task Given_CurrentSchema_When_MigrateFalse_Then_Succeeds()
  {
    await _commandBus.ExecuteAsync(new MigrateDatabaseCommand(Migrate: true));

    await _commandBus.ExecuteAsync(new MigrateDatabaseCommand(Migrate: false));

    Assert.Empty(await _krakenar.Database.GetPendingMigrationsAsync());
  }

  [Fact(DisplayName = "It should throw DatabaseMigrationsPendingException when Migrate is false and the database is empty.")]
  public async Task Given_EmptyDatabase_When_MigrateFalse_Then_ThrowsPending()
  {
    DatabaseMigrationsPendingException exception = await Assert.ThrowsAsync<DatabaseMigrationsPendingException>(
      () => _commandBus.ExecuteAsync(new MigrateDatabaseCommand(Migrate: false)));

    IEnumerable<string> pending = Assert.IsAssignableFrom<IEnumerable<string>>(exception.Data["PendingMigrations"]);
    Assert.Contains(LatestMigration, pending);
    Assert.Empty(await _krakenar.Database.GetAppliedMigrationsAsync());
  }

  [Fact(DisplayName = "It should throw DatabaseMigrationsPendingException when Migrate is false and a migration is pending.")]
  public async Task Given_PendingMigration_When_MigrateFalse_Then_ThrowsPending()
  {
    await _commandBus.ExecuteAsync(new MigrateDatabaseCommand(Migrate: true));
    await _krakenar.Database.ExecuteSqlRawAsync(
      """DELETE FROM "__EFMigrationsHistory" WHERE "MigrationId" = {0}""",
      LatestMigration);

    DatabaseMigrationsPendingException exception = await Assert.ThrowsAsync<DatabaseMigrationsPendingException>(
      () => _commandBus.ExecuteAsync(new MigrateDatabaseCommand(Migrate: false)));

    IEnumerable<string> pending = Assert.IsAssignableFrom<IEnumerable<string>>(exception.Data["PendingMigrations"]);
    Assert.Equal(LatestMigration, Assert.Single(pending));
  }
}
