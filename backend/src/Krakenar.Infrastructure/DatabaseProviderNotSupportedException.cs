namespace Krakenar.Infrastructure;

public sealed class DatabaseProviderNotSupportedException : NotSupportedException
{
  public DatabaseProviderNotSupportedException(DatabaseProvider databaseProvider)
    : base("The specified database provider is not supported.")
  {
    Data["DatabaseProvider"] = databaseProvider;
  }
}
