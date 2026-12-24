using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms.Validators;
using Krakenar.Core.Settings;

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

    RealmId realmId = new(command.Id);
    Realm realm = await _realmRepository.LoadAsync(realmId, cancellationToken)
      ?? throw new EntityNotFoundException(realmId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Update, realm, cancellationToken);

    if (!string.IsNullOrWhiteSpace(payload.UniqueSlug))
    {
      realm.SetUniqueSlug(new Slug(payload.UniqueSlug), _applicationContext.Timestamp, _applicationContext.Party);
    }
    realm.Update(
      payload.DisplayName is null ? null : new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName.Value)),
      payload.Description is null ? null : new Optional<Description>(Description.TryCreate(payload.Description.Value)),
      payload.Url is null ? null : new Optional<Url>(Url.TryCreate(payload.Url.Value)),
      payload.UniqueNameSettings is null ? null : UniqueNameSettings.Create(payload.UniqueNameSettings),
      payload.PasswordSettings is null ? null : PasswordSettings.Create(payload.PasswordSettings),
      payload.RequireUniqueEmail,
      payload.RequireConfirmedAccount,
      payload.CustomAttributes is null ? null : CustomAttributesHelper.ToDictionary(payload.CustomAttributes),
      _applicationContext.Timestamp,
      _applicationContext.Party);

    await _realmManager.SaveAsync(realm, cancellationToken);

    return await _realmQuerier.ReadAsync(realm, cancellationToken);
  }
}
