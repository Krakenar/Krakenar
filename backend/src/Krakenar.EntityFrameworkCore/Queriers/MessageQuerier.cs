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

  public async Task<MessageDto> ReadAsync(Message message, CancellationToken cancellationToken)
  {
    return await ReadAsync(message.Id, cancellationToken)
      ?? throw new InvalidOperationException($"The message entity 'StreamId={message.Id}' was not found.");
  }
  public async Task<MessageDto?> ReadAsync(MessageId id, CancellationToken cancellationToken)
  {
    MessageEntity? message = await _database.Messages.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Sender).ThenInclude(x => x!.Realm)
      .Include(x => x.Recipients).ThenInclude(x => x.User).ThenInclude(x => x!.Realm)
      .Include(x => x.Template).ThenInclude(x => x!.Realm)
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return message is null ? null : await MapAsync(message, cancellationToken);
  }
  public async Task<MessageDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    MessageEntity? message = await _database.Messages.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Sender).ThenInclude(x => x!.Realm)
      .Include(x => x.Recipients).ThenInclude(x => x.User).ThenInclude(x => x!.Realm)
      .Include(x => x.Template).ThenInclude(x => x!.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return message is null ? null : await MapAsync(message, cancellationToken);
  }

  public async Task<SearchResults<MessageDto>> SearchAsync(SearchMessagesPayload payload, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): search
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
