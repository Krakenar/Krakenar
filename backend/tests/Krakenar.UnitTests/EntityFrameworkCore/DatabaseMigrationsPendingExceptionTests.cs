using Krakenar.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore;

[Trait(Traits.Category, Categories.Unit)]
public class DatabaseMigrationsPendingExceptionTests
{
  [Fact(DisplayName = "ctor: it should keep the pending migrations and the startup guidance.")]
  public void Given_PendingMigrations_When_Constructed_Then_DataAndMessageSet()
  {
    string[] pending = ["20261225020631_AddTelemetry"];

    DatabaseMigrationsPendingException exception = new(pending);

    Assert.Equal(pending, exception.Data["PendingMigrations"]);
    Assert.Contains("schema is behind", exception.Message, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("Database:Migrate", exception.Message, StringComparison.Ordinal);
    Assert.Contains("DATABASE_MIGRATE", exception.Message, StringComparison.Ordinal);
  }

  [Fact(DisplayName = "ThrowIfAny: it should not throw when no migration is pending.")]
  public void Given_NoPendingMigration_When_ThrowIfAny_Then_DoesNotThrow()
  {
    DatabaseMigrationsPendingException.ThrowIfAny([]);
  }

  [Fact(DisplayName = "ThrowIfAny: it should throw when at least one migration is pending.")]
  public void Given_PendingMigration_When_ThrowIfAny_Then_Throws()
  {
    string[] pending = ["20261224032007_AddMissingIndexes", "20261225020631_AddTelemetry"];

    DatabaseMigrationsPendingException exception = Assert.Throws<DatabaseMigrationsPendingException>(
      () => DatabaseMigrationsPendingException.ThrowIfAny(pending));

    Assert.Equal(pending, exception.Data["PendingMigrations"]);
  }
}
