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
    UserEntity? user = await _database.Users.AsNoTracking().AsSplitQuery()
      .Include(x => x.Realm)
      .Include(x => x.Identifiers)
      .Include(x => x.Roles).ThenInclude(x => x.Role).ThenInclude(x => x!.Realm)
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return user is null ? null : await MapAsync(user, cancellationToken);
  }
  public async Task<UserDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    UserEntity? user = await _database.Users.AsNoTracking().AsSplitQuery()
      .Include(x => x.Realm)
      .Include(x => x.Identifiers)
      .Include(x => x.Roles).ThenInclude(x => x.Role).ThenInclude(x => x!.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return user is null ? null : await MapAsync(user, cancellationToken);
  }
  public async Task<UserDto?> ReadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    UserEntity? user = await _database.Users.AsNoTracking().AsSplitQuery()
      .Include(x => x.Realm)
      .Include(x => x.Identifiers)
      .Include(x => x.Roles).ThenInclude(x => x.Role).ThenInclude(x => x!.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.UniqueNameNormalized == UniqueName.Normalize(uniqueName), cancellationToken);
    return user is null ? null : await MapAsync(user, cancellationToken);
  }
  public async Task<UserDto?> ReadAsync(CustomIdentifierDto customIdentifier, CancellationToken cancellationToken)
  {
    string key = customIdentifier.Key.Trim();
    string value = customIdentifier.Value.Trim();

    UserEntity? user = await _database.Users.AsNoTracking().AsSplitQuery()
      .Include(x => x.Realm)
      .Include(x => x.Identifiers)
      .Include(x => x.Roles).ThenInclude(x => x.Role).ThenInclude(x => x!.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Identifiers.Any(identifier => identifier.Key == key && identifier.Value == value), cancellationToken);
    return user is null ? null : await MapAsync(user, cancellationToken);
  }
  public async Task<IReadOnlyCollection<UserDto>> ReadAsync(IEmail email, CancellationToken cancellationToken)
  {
    UserEntity[] users = await _database.Users.AsNoTracking().AsSplitQuery()
      .Include(x => x.Realm)
      .Include(x => x.Identifiers)
      .Include(x => x.Roles).ThenInclude(x => x.Role).ThenInclude(x => x!.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .Where(x => x.EmailAddressNormalized == Email.Normalize(email.Address))
      .ToArrayAsync(cancellationToken);
    return await MapAsync(users, cancellationToken);
  }

  public async Task<SearchResults<UserDto>> SearchAsync(SearchUsersPayload payload, CancellationToken cancellationToken)
  {
    IQueryable<UserEntity> query = _database.Users.AsNoTracking().AsSplitQuery()
      .Include(x => x.Realm)
      .Include(x => x.Identifiers)
      .Include(x => x.Roles).ThenInclude(x => x.Role).ThenInclude(x => x!.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .ApplyIdFilter(payload.Ids, x => x.Id)
      .ApplyTextSearch(payload.Search, pattern => user
        => EF.Functions.Like(user.UniqueName, pattern, @"\")
        || EF.Functions.Like(user.AddressFormatted, pattern, @"\")
        || EF.Functions.Like(user.EmailAddress, pattern, @"\")
        || EF.Functions.Like(user.PhoneE164Formatted, pattern, @"\")
        || EF.Functions.Like(user.FirstName, pattern, @"\")
        || EF.Functions.Like(user.MiddleName, pattern, @"\")
        || EF.Functions.Like(user.LastName, pattern, @"\")
        || EF.Functions.Like(user.Nickname, pattern, @"\")
        || EF.Functions.Like(user.Gender, pattern, @"\")
        || EF.Functions.Like(user.Locale, pattern, @"\")
        || EF.Functions.Like(user.TimeZone, pattern, @"\"));

    if (payload.HasPassword.HasValue)
    {
      query = query.Where(x => x.HasPassword == payload.HasPassword.Value);
    }
    if (payload.IsDisabled.HasValue)
    {
      query = query.Where(x => x.IsDisabled == payload.IsDisabled.Value);
    }
    if (payload.IsConfirmed.HasValue)
    {
      query = query.Where(x => x.IsConfirmed == payload.IsConfirmed.Value);
    }
    if (payload.HasAuthenticated.HasValue)
    {
      query = payload.HasAuthenticated.Value ? query.Where(x => x.AuthenticatedOn != null) : query.Where(x => x.AuthenticatedOn == null);
    }
    if (payload.RoleId.HasValue)
    {
      Guid roleId = payload.RoleId.Value;
      query = query.Where(x => x.Roles.Any(y => y.Role!.Id == roleId));
    }

    long total = await query.LongCountAsync(cancellationToken);

    if (payload.Limit < 1)
    {
      return new SearchResults<UserDto>(total);
    }

    IOrderedQueryable<UserEntity>? ordered = null;
    foreach (SortOption<UserSort> sort in payload.Sort)
    {
      switch (sort.Field)
      {
        case UserSort.AuthenticatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.AuthenticatedOn) : query.OrderBy(x => x.AuthenticatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.AuthenticatedOn) : ordered.ThenBy(x => x.AuthenticatedOn));
          break;
        case UserSort.Birthdate:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.Birthdate) : query.OrderBy(x => x.Birthdate))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.Birthdate) : ordered.ThenBy(x => x.Birthdate));
          break;
        case UserSort.CreatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.CreatedOn) : query.OrderBy(x => x.CreatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.CreatedOn) : ordered.ThenBy(x => x.CreatedOn));
          break;
        case UserSort.DisabledOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.DisabledOn) : query.OrderBy(x => x.DisabledOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.DisabledOn) : ordered.ThenBy(x => x.DisabledOn));
          break;
        case UserSort.EmailAddress:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.EmailAddress) : query.OrderBy(x => x.EmailAddress))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.EmailAddress) : ordered.ThenBy(x => x.EmailAddress));
          break;
        case UserSort.FirstName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.FirstName) : query.OrderBy(x => x.FirstName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.FirstName) : ordered.ThenBy(x => x.FirstName));
          break;
        case UserSort.FullName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.FullName ?? x.UniqueName) : query.OrderBy(x => x.FullName ?? x.UniqueName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.FullName ?? x.UniqueName) : ordered.ThenBy(x => x.FullName ?? x.UniqueName));
          break;
        case UserSort.LastName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.LastName) : query.OrderBy(x => x.LastName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.LastName) : ordered.ThenBy(x => x.LastName));
          break;
        case UserSort.MiddleName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.MiddleName) : query.OrderBy(x => x.MiddleName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.MiddleName) : ordered.ThenBy(x => x.MiddleName));
          break;
        case UserSort.Nickname:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.Nickname) : query.OrderBy(x => x.Nickname))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.Nickname) : ordered.ThenBy(x => x.Nickname));
          break;
        case UserSort.PasswordChangedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.PasswordChangedOn) : query.OrderBy(x => x.PasswordChangedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.PasswordChangedOn) : ordered.ThenBy(x => x.PasswordChangedOn));
          break;
        case UserSort.PhoneNumber:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.PhoneNumber) : query.OrderBy(x => x.PhoneNumber))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.PhoneNumber) : ordered.ThenBy(x => x.PhoneNumber));
          break;
        case UserSort.UniqueName:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UniqueName) : query.OrderBy(x => x.UniqueName))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UniqueName) : ordered.ThenBy(x => x.UniqueName));
          break;
        case UserSort.UpdatedOn:
          ordered = (ordered is null)
            ? (sort.Direction == SortDirection.Descending ? query.OrderByDescending(x => x.UpdatedOn) : query.OrderBy(x => x.UpdatedOn))
            : (sort.Direction == SortDirection.Descending ? ordered.ThenByDescending(x => x.UpdatedOn) : ordered.ThenBy(x => x.UpdatedOn));
          break;
      }
    }
    query = ordered is null ? query.OrderBy(x => x.FullName ?? x.UniqueName) : ordered.ThenBy(x => x.UserId);

    query = query.Skip(payload.Offset).Take(payload.Limit);

    UserEntity[] entities = await query.ToArrayAsync(cancellationToken);
    IReadOnlyCollection<UserDto> users = await MapAsync(entities, cancellationToken);

    return new SearchResults<UserDto>(users, total);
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
