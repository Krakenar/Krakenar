using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Passwords;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Passwords;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.Infrastructure.Actors;
using Microsoft.EntityFrameworkCore;

namespace Krakenar.EntityFrameworkCore.Queriers;

internal sealed class OneTimePasswordQuerier : IOneTimePasswordQuerier
{
  private readonly IActorService _actorService;
  private readonly IApplicationContext _applicationContext;
  private readonly KrakenarContext _database;

  public OneTimePasswordQuerier(IActorService actorService, IApplicationContext applicationContext, KrakenarContext database)
  {
    _actorService = actorService;
    _applicationContext = applicationContext;
    _database = database;
  }

  public async Task<OneTimePasswordDto> ReadAsync(OneTimePassword oneTimePassword, CancellationToken cancellationToken)
  {
    return await ReadAsync(oneTimePassword.Id, cancellationToken)
      ?? throw new InvalidOperationException($"The One-Time Password (OTP) entity 'StreamId={oneTimePassword.Id}' was not found.");
  }
  public async Task<OneTimePasswordDto?> ReadAsync(OneTimePasswordId id, CancellationToken cancellationToken)
  {
    OneTimePasswordEntity? oneTimePassword = await _database.OneTimePasswords.AsNoTracking().AsSplitQuery()
      .Include(x => x.Realm)
      .Include(x => x.User).ThenInclude(x => x!.Realm)
      .Include(x => x.User).ThenInclude(x => x!.Identifiers)
      .Include(x => x.User).ThenInclude(x => x!.Roles).ThenInclude(x => x.Role).ThenInclude(x => x!.Realm)
      .SingleOrDefaultAsync(x => x.StreamId == id.Value, cancellationToken);
    return oneTimePassword is null ? null : await MapAsync(oneTimePassword, cancellationToken);
  }
  public async Task<OneTimePasswordDto?> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    OneTimePasswordEntity? oneTimePassword = await _database.OneTimePasswords.AsNoTracking().AsSplitQuery()
      .Include(x => x.Realm)
      .Include(x => x.User).ThenInclude(x => x!.Realm)
      .Include(x => x.User).ThenInclude(x => x!.Identifiers)
      .Include(x => x.User).ThenInclude(x => x!.Roles).ThenInclude(x => x.Role).ThenInclude(x => x!.Realm)
      .WhereRealm(_applicationContext.RealmId)
      .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    return oneTimePassword is null ? null : await MapAsync(oneTimePassword, cancellationToken);
  }

  private async Task<OneTimePasswordDto> MapAsync(OneTimePasswordEntity oneTimePassword, CancellationToken cancellationToken)
  {
    return (await MapAsync([oneTimePassword], cancellationToken)).Single();
  }
  private async Task<IReadOnlyCollection<OneTimePasswordDto>> MapAsync(IEnumerable<OneTimePasswordEntity> oneTimePasswords, CancellationToken cancellationToken)
  {
    IEnumerable<ActorId> actorIds = oneTimePasswords.SelectMany(oneTimePassword => oneTimePassword.GetActorIds());
    IReadOnlyDictionary<ActorId, ActorDto> actors = await _actorService.FindAsync(actorIds, cancellationToken);
    Mapper mapper = new(actors);
    return oneTimePasswords.Select(mapper.ToOneTimePassword).ToList().AsReadOnly();
  }
}
