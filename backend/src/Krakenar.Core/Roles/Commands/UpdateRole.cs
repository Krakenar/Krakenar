using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Core.Permissions;
using Krakenar.Core.Roles.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Roles.Commands;

public sealed record UpdateRoleCommand(Guid Id, UpdateRolePayload Payload) : ICommand<RoleDto>;

internal sealed class UpdateRoleCommandHandler : ICommandHandler<UpdateRoleCommand, RoleDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly IRoleManager _roleManager;
  private readonly IRoleQuerier _roleQuerier;
  private readonly IRoleRepository _roleRepository;

  public UpdateRoleCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IRoleManager roleManager,
    IRoleQuerier roleQuerier,
    IRoleRepository roleRepository)
  {
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _roleManager = roleManager;
    _roleQuerier = roleQuerier;
    _roleRepository = roleRepository;
  }

  public async Task<RoleDto> HandleAsync(UpdateRoleCommand command, CancellationToken cancellationToken)
  {
    UpdateRolePayload payload = command.Payload;
    new UpdateRoleValidator(_applicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    Role role = await _roleRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(_applicationContext.Realm?.Id, Role.EntityType, command.Id, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Update, role, cancellationToken);

    if (!string.IsNullOrWhiteSpace(payload.UniqueName))
    {
      UniqueName uniqueName = new(_applicationContext.UniqueNameSettings, payload.UniqueName);
      role.SetUniqueName(uniqueName, changedOn: null, _applicationContext.Party);
    }
    role.Update(
      payload.DisplayName is null ? null : new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName.Value)),
      payload.Description is null ? null : new Optional<Description>(Description.TryCreate(payload.Description.Value)),
      payload.CustomAttributes?.ToValueObjects(),
      updatedOn: null,
      _applicationContext.Party);

    await _roleManager.EnsureUniqueAsync(role, cancellationToken);

    _roleRepository.Update(role);

    await _applicationContext.SaveChangesAsync(cancellationToken);

    return await _roleQuerier.ReadAsync(role, cancellationToken);
  }
}
