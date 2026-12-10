using Krakenar.Contracts.Realms;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core.Realms.Commands;

public sealed record DeleteRealmCommand(Guid Id) : ICommand<RealmDto>;

internal sealed class DeleteRealmCommandHandler : ICommandHandler<DeleteRealmCommand, RealmDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;

  public DeleteRealmCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IRealmQuerier realmQuerier,
    IRealmRepository realmRepository)
  {
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _realmQuerier = realmQuerier;
    _realmRepository = realmRepository;
  }

  public async Task<RealmDto> HandleAsync(DeleteRealmCommand command, CancellationToken cancellationToken)
  {
    RealmId realmId = new(command.Id);
    Realm realm = await _realmRepository.LoadAsync(realmId, cancellationToken)
      ?? throw new EntityNotFoundException(realmId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Delete, realm, cancellationToken);

    RealmDto dto = await _realmQuerier.ReadAsync(realm, cancellationToken);

    // TODO(fpion): delete everything!

    realm.Delete(_applicationContext.Timestamp, _applicationContext.Party);
    await _realmRepository.SaveAsync(realm, cancellationToken);

    return dto;
  }
}
