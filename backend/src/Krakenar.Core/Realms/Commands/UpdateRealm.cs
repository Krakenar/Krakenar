using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms.Validators;
using Krakenar.Core.Settings;
using Logitar.CQRS;

namespace Krakenar.Core.Realms.Commands;

public sealed record UpdateRealmCommand(Guid Id, UpdateRealmPayload Payload) : ICommand<RealmDto>;

internal sealed class UpdateRealmCommandHandler : ICommandHandler<UpdateRealmCommand, RealmDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly IRealmManager _realmManager;
  private readonly IRealmQuerier _realmQuerier;
  private readonly IRealmRepository _realmRepository;

  public UpdateRealmCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IRealmManager realmManager,
    IRealmQuerier realmQuerier,
    IRealmRepository realmRepository)
  {
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _realmManager = realmManager;
    _realmQuerier = realmQuerier;
    _realmRepository = realmRepository;
  }

  public async Task<RealmDto> HandleAsync(UpdateRealmCommand command, CancellationToken cancellationToken)
  {
    UpdateRealmPayload payload = command.Payload;
    new UpdateRealmValidator().ValidateAndThrow(payload);

    Realm realm = await _realmRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(_applicationContext.Realm?.Id, Realm.EntityType, command.Id, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Update, realm, cancellationToken);

    if (!string.IsNullOrWhiteSpace(payload.UniqueSlug))
    {
      realm.SetUniqueSlug(new Slug(payload.UniqueSlug), changedOn: null, _applicationContext.Party);
    }
    realm.Update(
      payload.DisplayName is null ? null : new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName.Value)),
      payload.Description is null ? null : new Optional<Description>(Description.TryCreate(payload.Description.Value)),
      payload.Url is null ? null : new Optional<Url>(Url.TryCreate(payload.Url.Value)),
      payload.UniqueNameSettings is null ? null : new UniqueNameSettings(payload.UniqueNameSettings),
      payload.PasswordSettings is null ? null : new PasswordSettings(payload.PasswordSettings),
      payload.RequireUniqueEmail,
      payload.RequireConfirmedAccount,
      payload.CustomAttributes?.ToValueObjects(),
      updatedOn: null,
      _applicationContext.Party);

    await _realmManager.EnsureUniqueAsync(realm, cancellationToken);

    _realmRepository.Update(realm);

    await _applicationContext.SaveChangesAsync(cancellationToken);

    return await _realmQuerier.ReadAsync(realm, cancellationToken);
  }
}
