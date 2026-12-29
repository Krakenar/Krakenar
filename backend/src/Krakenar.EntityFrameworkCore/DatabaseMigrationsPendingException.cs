namespace Krakenar.EntityFrameworkCore;

public sealed class DatabaseMigrationsPendingException : Exception
{
  public DatabaseMigrationsPendingException(IEnumerable<string> pendingMigrations)
    : base("The database schema is behind the application. Apply pending migrations before starting the API, or set Database:Migrate / DATABASE_MIGRATE to true.")
  {
    Data["PendingMigrations"] = pendingMigrations;
  }

  public static void ThrowIfAny(IEnumerable<string> pendingMigrations)
  {
    if (pendingMigrations.Any())
    {
      throw new DatabaseMigrationsPendingException(pendingMigrations);
    }
  }
}
