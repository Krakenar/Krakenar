using Krakenar.Core.Cqrs;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore;

public sealed record MigrateDatabaseCommand : ICommand;

public class MigrateDatabaseCommandHandler : ICommandHandler<MigrateDatabaseCommand, Unit>
{
  protected virtual KrakenarContext Krakenar { get; }

  public MigrateDatabaseCommandHandler(KrakenarContext krakenar)
  {
    Krakenar = krakenar;
  }

  public virtual async Task<Unit> HandleAsync(MigrateDatabaseCommand command, CancellationToken cancellationToken)
  {
    await Krakenar.Database.MigrateAsync(cancellationToken);

    return Unit.Value;
  }
}
