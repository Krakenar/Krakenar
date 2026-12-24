using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Dashboard;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Dashboard;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal sealed class DashboardQuerier : IDashboardQuerier
{
  private const int ActiveSessionLimit = 10;

  private readonly IActorService _actorService;
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public DashboardQuerier(IActorService actorService, IApplicationContext applicationContext, KrakenarContext database)
  {
    _actorService = actorService;
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task<StatisticsDto> GetStatisticsAsync(CancellationToken cancellationToken)
  {
    StatisticsDto statistics = new()
    {
      RealmCount = await _database.Realms.CountAsync(cancellationToken),
      UserCount = await _database.Users.WhereRealm(_applicationContext.RealmId).CountAsync(cancellationToken),
      SessionCount = await _database.Sessions.WhereRealm(_applicationContext.RealmId).CountAsync(cancellationToken),
      MessageCount = await _database.Messages.WhereRealm(_applicationContext.RealmId).CountAsync(cancellationToken),
      ContentCount = await _database.Contents.WhereRealm(_applicationContext.RealmId).CountAsync(cancellationToken)
    };

    SessionEntity[] entities = await _database.Sessions.AsNoTracking().AsSplitQuery()
      .Include(x => x.User).ThenInclude(x => x!.Realm)
      .Include(x => x.User).ThenInclude(x => x!.Identifiers)
      .Include(x => x.User).ThenInclude(x => x!.Roles).ThenInclude(x => x.Role).ThenInclude(x => x!.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.IsActive)
      .OrderByDescending(x => x.UpdatedOn)
      .Take(ActiveSessionLimit)
      .ToArrayAsync(cancellationToken);

    IEnumerable<ActorId> actorIds = entities.SelectMany(session => session.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    statistics.Sessions.AddRange(entities.Select(mapper.ToSession));

    return statistics;
  }
}
