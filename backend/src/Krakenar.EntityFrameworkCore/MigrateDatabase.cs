using Krakenar.Core.Cqrs;
using Krakenar.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore;

public sealed record MigrateDatabaseCommand : ICommand;

public class MigrateDatabaseCommandHandler : ICommandHandler<MigrateDatabaseCommand, Unit>
{
  protected virtual KrakenarContext Krakenar { get; }
  protected virtual DatabaseSettings Settings { get; }

  public MigrateDatabaseCommandHandler(KrakenarContext krakenar, DatabaseSettings settings)
  {
    Krakenar = krakenar;
    Settings = settings;
  }

  public virtual async Task<Unit> HandleAsync(MigrateDatabaseCommand command, CancellationToken cancellationToken)
  {
    if (Settings.Migrate)
    {
      await Krakenar.Database.MigrateAsync(cancellationToken);
    }
    else
    {
      IEnumerable<string> pending = await Krakenar.Database.GetPendingMigrationsAsync(cancellationToken);
      DatabaseMigrationsPendingException.ThrowIfAny(pending);
    }

    return Unit.Value;
  }
}
