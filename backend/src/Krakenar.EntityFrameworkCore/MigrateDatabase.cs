using Krakenar.Core.Cqrs;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore;

public sealed record MigrateDatabaseCommand(bool Migrate) : ICommand;

public class MigrateDatabaseCommandHandler : ICommandHandler<MigrateDatabaseCommand, Unit>
{
  protected virtual KrakenarContext Krakenar { get; }

  public MigrateDatabaseCommandHandler(KrakenarContext krakenar)
  {
    Krakenar = krakenar;
  }

  public virtual async Task<Unit> HandleAsync(MigrateDatabaseCommand command, CancellationToken cancellationToken)
  {
    if (command.Migrate)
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
