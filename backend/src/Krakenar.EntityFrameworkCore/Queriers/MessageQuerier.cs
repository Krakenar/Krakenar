using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Search;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Messages;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal sealed class MessageQuerier : IMessageQuerier
{
  private readonly IActorService _actorService;
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public MessageQuerier(IActorService actorService, IApplicationContext applicationContext, KrakenarContext database)
  {
    _actorService = actorService;
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task<IReadOnlyCollection<MessageId>> FindDuePendingIdsAsync(int limit, CancellationToken cancellationToken)
  {
    DateTime timestamp = DateTime.UtcNow;
    string[] streamIds = await _database.Messages
      .Where(x => x.ScheduledOn <= timestamp && x.Status == MessageStatus.Pending)
      .OrderBy(x => x.ScheduledOn).ThenBy(x => x.MessageId)
      .Take(limit)
      .Select(x => x.StreamId)
      .ToArrayAsync(cancellationToken);
    return streamIds.Select(streamId => new MessageId(streamId)).ToList().AsReadOnly();
  }

  public async Task<MessageDto> ReadAsync(Message message, CancellationToken cancellationToken)
  {
    return await ReadAsync(message.Id, cancellationToken)
      ?? throw new InvalidOperationException($"The message entity 'StreamId={message.Id}' was not found.");
  }
  public async Task<MessageDto?> ReadAsync(MessageId id, CancellationToken cancellationToken)
  {
    MessageEntity? message = await _database.Messages.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Sender)
      .Include(x => x.Recipients).ThenInclude(x => x.User)
      .Include(x => x.Template)
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return message is null ? null : await MapAsync(message, cancellationToken);
  }
  public async Task<MessageDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    MessageEntity? message = await _database.Messages.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Sender)
      .Include(x => x.Recipients).ThenInclude(x => x.User)
      .Include(x => x.Template)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return message is null ? null : await MapAsync(message, cancellationToken);
  }

  public async Task<SearchResults<MessageDto>> SearchAsync(SearchMessagesPayload payload, CancellationToken cancellationToken)
  {
    IQueryable<MessageEntity> query = _database.Messages.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Sender)
      .Include(x => x.Template)
      .WhereRealm(_applicationContext.RealmId)
      .ApplyIdFilter(payload.Ids, x => x.Id)
      .ApplyTextSearch(payload.Search, pattern => message
        => EF.Functions.Like(message.Subject, pattern, @"\"));

    if (payload.SenderId.HasValue)
    {
      query = query.Where(x => x.Sender!.Id == payload.SenderId.Value);
    }
    if (payload.TemplateId.HasValue)
    {
      query = query.Where(x => x.Template!.Id == payload.TemplateId.Value);
    }
    if (payload.UserId.HasValue)
    {
      Guid userId = payload.UserId.Value;
      query = query.Where(x => x.Recipients.Any(recipient => recipient.User!.Id == userId));
    }
    if (payload.IsDemo.HasValue)
    {
      query = query.Where(x => x.IsDemo == payload.IsDemo.Value);
    }
    if (payload.Status.HasValue)
    {
      query = query.Where(x => x.Status == payload.Status.Value);
    }

    long total = await query.LongCountAsync(cancellationToken);

    if (payload.Limit < 1)
    {
      return new SearchResults<MessageDto>(total);
    }

    IOrderedQueryable<MessageEntity>? ordered = null;
    foreach (SortOption<MessageSort> sort in payload.Sort)
    {
      switch (sort.Field)
      {
        case MessageSort.CreatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.CreatedOn) : query.OrderBy(x => x.CreatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.CreatedOn) : ordered.ThenBy(x => x.CreatedOn));
          break;
        case MessageSort.UpdatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UpdatedOn) : query.OrderBy(x => x.UpdatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UpdatedOn) : ordered.ThenBy(x => x.UpdatedOn));
          break;
      }
    }
    query = ordered is null ? query.OrderByDescending(x => x.CreatedOn) : ordered.ThenBy(x => x.MessageId);

    query = query.Skip(payload.Offset).Take(payload.Limit);

    MessageEntity[] entities = await query.ToArrayAsync(cancellationToken);
    IReadOnlyCollection<MessageDto> messages = await MapAsync(entities, cancellationToken);

    return new SearchResults<MessageDto>(messages, total);
  }

  private async Task<MessageDto> MapAsync(MessageEntity message, CancellationToken cancellationToken)
  {
    return (await MapAsync([message], cancellationToken)).Single();
  }
  private async Task<IReadOnlyCollection<MessageDto>> MapAsync(IEnumerable<MessageEntity> messages, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = messages.SelectMany(message => message.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    return messages.Select(mapper.ToMessage).ToList().AsReadOnly();
  }
}
