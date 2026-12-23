using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal class PublishedContentQuerier : IPublishedContentQuerier
{
  private readonly IActorService _actorService;
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public PublishedContentQuerier(IActorService actorService, IApplicationContext applicationContext, KrakenarContext database)
  {
    _actorService = actorService;
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task<PublishedContentDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    PublishedContentEntity[] contents = await _database.PublishedContents.AsNoTracking()
      .Include(x => x.Content)
      .Where(x => x.Content!.RealmId == _applicationContext.RealmRowId && x.Content!.Id == id)
      .ToArrayAsync(cancellationToken);

    if (contents.Length < 1)
    {
      return null;
    }

    IEnumerable<ActorId> actorIds = contents.SelectMany(content => content.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    return mapper.ToPublishedContent(contents);
  }

  public async Task<PublishedContentDto?> ReadAsync(PublishedContentKey key, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): implement
  }
}
