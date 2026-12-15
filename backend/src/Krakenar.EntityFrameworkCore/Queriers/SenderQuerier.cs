using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Senders;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Senders;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal sealed class SenderQuerier : ISenderQuerier
{
  private readonly IActorService _actorService;
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public SenderQuerier(IActorService actorService, IApplicationContext applicationContext, KrakenarContext database)
  {
    _actorService = actorService;
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task<int> CountAsync(SenderKind kind, CancellationToken cancellationToken)
  {
    return await _database.Senders.AsNoTracking()
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.Kind == kind)
      .CountAsync(cancellationToken);
  }

  public async Task<bool> DefaultExistsAsync(SenderKind kind, CancellationToken cancellationToken)
  {
    return await _database.Senders.AsNoTracking()
      .WhereRealm(_applicationContext.RealmId)
      .AnyAsync(x => x.Kind == kind && x.IsDefault, cancellationToken);
  }

  public async Task<SenderDto> ReadAsync(Sender sender, CancellationToken cancellationToken)
  {
    return await ReadAsync(sender.Id, cancellationToken)
      ?? throw new InvalidOperationException($"The sender entity 'StreamId={sender.Id}' was not found.");
  }
  public async Task<SenderDto?> ReadAsync(SenderId id, CancellationToken cancellationToken)
  {
    SenderEntity? sender = await _database.Senders.AsNoTracking()
      .Include(x => x.Realm)
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return sender is null ? null : await MapAsync(sender, cancellationToken);
  }
  public async Task<SenderDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    SenderEntity? sender = await _database.Senders.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return sender is null ? null : await MapAsync(sender, cancellationToken);
  }
  public async Task<SenderDto?> ReadDefaultAsync(SenderKind kind, CancellationToken cancellationToken)
  {
    SenderEntity? sender = await _database.Senders.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Kind == kind && x.IsDefault, cancellationToken);
    return sender is null ? null : await MapAsync(sender, cancellationToken);
  }

  public async Task<SearchResults<SenderDto>> SearchAsync(SearchSendersPayload payload, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): search
  }

  private async Task<SenderDto> MapAsync(SenderEntity sender, CancellationToken cancellationToken)
  {
    return (await MapAsync([sender], cancellationToken)).Single();
  }
  private async Task<IReadOnlyCollection<SenderDto>> MapAsync(IEnumerable<SenderEntity> senders, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = senders.SelectMany(sender => sender.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    return senders.Select(mapper.ToSender).ToList().AsReadOnly();
  }
}
