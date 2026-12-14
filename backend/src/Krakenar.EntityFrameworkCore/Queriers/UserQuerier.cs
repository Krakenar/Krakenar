using Krakenar.Contracts;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Users;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Contacts;
using Krakenar.Core.Users;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal sealed class UserQuerier : IUserQuerier
{
  private readonly IActorService _actorService;
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public UserQuerier(IActorService actorService, IApplicationContext applicationContext, KrakenarContext database)
  {
    _actorService = actorService;
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task<bool> AnyAsync(CancellationToken cancellationToken)
  {
    return await _database.Users.AsNoTracking()
      .WhereRealm(_applicationContext.RealmId)
      .AnyAsync(cancellationToken);
  }

  public async Task<UserId?> FindIdAsync(string uniqueName, CancellationToken cancellationToken)
  {
    string? streamId = await _database.Users.AsNoTracking()
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.UniqueNameNormalized == UniqueName.Normalize(uniqueName))
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : new UserId(streamId);
  }
  public async Task<UserId?> FindIdAsync(CustomIdentifierDto customIdentifier, CancellationToken cancellationToken)
  {
    string key = customIdentifier.Key.Trim();
    string value = customIdentifier.Value.Trim();

    string? streamId = await _database.Users.AsNoTracking()
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.Identifiers.Any(identifier => identifier.Key == key && identifier.Value == value))
      .Select(x => x.StreamId)
      .SingleOrDefaultAsync(cancellationToken);
    return streamId is null ? null : new UserId(streamId);
  }
  public async Task<IReadOnlyCollection<UserId>> FindIdsAsync(IEmail email, CancellationToken cancellationToken)
  {
    string[] streamIds = await _database.Users.AsNoTracking()
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.EmailAddressNormalized == Email.Normalize(email.Address))
      .Select(x => x.StreamId)
      .ToArrayAsync(cancellationToken);
    return streamIds.Select(streamId => new UserId(streamId)).ToList().AsReadOnly();
  }

  public async Task<UserDto> ReadAsync(User user, CancellationToken cancellationToken)
  {
    return await ReadAsync(user.Id, cancellationToken)
      ?? throw new InvalidOperationException($"The user entity 'StreamId={user.Id}' was not found.");
  }
  public async Task<UserDto?> ReadAsync(UserId id, CancellationToken cancellationToken)
  {
    UserEntity? user = await _database.Users.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Identifiers)
      .Include(x => x.Roles).ThenInclude(x => x.Realm)
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return user is null ? null : await MapAsync(user, cancellationToken);
  }
  public async Task<UserDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    UserEntity? user = await _database.Users.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Identifiers)
      .Include(x => x.Roles).ThenInclude(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return user is null ? null : await MapAsync(user, cancellationToken);
  }
  public async Task<UserDto?> ReadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    UserEntity? user = await _database.Users.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Identifiers)
      .Include(x => x.Roles).ThenInclude(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.UniqueNameNormalized == UniqueName.Normalize(uniqueName), cancellationToken);
    return user is null ? null : await MapAsync(user, cancellationToken);
  }
  public async Task<UserDto?> ReadAsync(CustomIdentifierDto customIdentifier, CancellationToken cancellationToken)
  {
    string key = customIdentifier.Key.Trim();
    string value = customIdentifier.Value.Trim();

    UserEntity? user = await _database.Users.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Identifiers)
      .Include(x => x.Roles).ThenInclude(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Identifiers.Any(identifier => identifier.Key == key && identifier.Value == value), cancellationToken);
    return user is null ? null : await MapAsync(user, cancellationToken);
  }
  public async Task<IReadOnlyCollection<UserDto>> ReadAsync(IEmail email, CancellationToken cancellationToken)
  {
    UserEntity[] users = await _database.Users.AsNoTracking()
      .Include(x => x.Realm)
      .Include(x => x.Identifiers)
      .Include(x => x.Roles).ThenInclude(x => x.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.EmailAddressNormalized == Email.Normalize(email.Address))
      .ToArrayAsync(cancellationToken);
    return await MapAsync(users, cancellationToken);
  }

  public async Task<SearchResults<UserDto>> SearchAsync(SearchUsersPayload payload, CancellationToken cancellationToken)
  {
    throw new NotImplementedException(); // TODO(fpion): implement
  }

  private async Task<UserDto> MapAsync(UserEntity user, CancellationToken cancellationToken)
  {
    return (await MapAsync([user], cancellationToken)).Single();
  }
  private async Task<IReadOnlyCollection<UserDto>> MapAsync(IEnumerable<UserEntity> users, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = users.SelectMany(user => user.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    return users.Select(mapper.ToUser).ToList().AsReadOnly();
  }
}
