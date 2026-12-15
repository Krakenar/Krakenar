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
    IQueryable<SenderEntity> query = _database.Senders.AsNoTracking()
      .Include(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .ApplyIdFilter(payload.Ids, x => x.Id)
      .ApplyTextSearch(payload.Search, pattern => sender
        => EF.Functions.Like(sender.EmailAddress, pattern, @"\")
        || EF.Functions.Like(sender.PhoneE164Formatted, pattern, @"\")
        || EF.Functions.Like(sender.DisplayName, pattern, @"\"));

    if (payload.Kind.HasValue)
    {
      query = query.Where(x => x.Kind == payload.Kind.Value);
    }
    if (payload.Provider.HasValue)
    {
      query = query.Where(x => x.Provider == payload.Provider.Value);
    }

    long total = await query.LongCountAsync(cancellationToken);

    if (payload.Limit < 1)
    {
      return new SearchResults<SenderDto>(total);
    }

    IOrderedQueryable<SenderEntity>? ordered = null;
    foreach (SortOption<SenderSort> sort in payload.Sort)
    {
      switch (sort.Field)
      {
        case SenderSort.CreatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.CreatedOn) : query.OrderBy(x => x.CreatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.CreatedOn) : ordered.ThenBy(x => x.CreatedOn));
          break;
        case SenderSort.DisplayName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.DisplayName ?? x.EmailAddress ?? x.PhoneE164Formatted) : query.OrderBy(x => x.DisplayName ?? x.EmailAddress ?? x.PhoneE164Formatted))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.DisplayName ?? x.EmailAddress ?? x.PhoneE164Formatted) : ordered.ThenBy(x => x.DisplayName ?? x.EmailAddress ?? x.PhoneE164Formatted));
          break;
        case SenderSort.EmailAddress:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.EmailAddress) : query.OrderBy(x => x.EmailAddress))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.EmailAddress) : ordered.ThenBy(x => x.EmailAddress));
          break;
        case SenderSort.PhoneNumber:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.PhoneNumber) : query.OrderBy(x => x.PhoneNumber))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.PhoneNumber) : ordered.ThenBy(x => x.PhoneNumber));
          break;
        case SenderSort.UpdatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UpdatedOn) : query.OrderBy(x => x.UpdatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UpdatedOn) : ordered.ThenBy(x => x.UpdatedOn));
          break;
      }
    }
    query = ordered is null ? query.OrderBy(x => x.DisplayName ?? x.EmailAddress ?? x.PhoneE164Formatted) : ordered.ThenBy(x => x.SenderId);

    query = query.Skip(payload.Offset).Take(payload.Limit);

    SenderEntity[] entities = await query.ToArrayAsync(cancellationToken);
    IReadOnlyCollection<SenderDto> senders = await MapAsync(entities, cancellationToken);

    return new SearchResults<SenderDto>(senders, total);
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
