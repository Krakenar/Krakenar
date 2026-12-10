using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Core.Permissions;
using Krakenar.Core.Roles.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Roles.Commands;

public sealed record CreateOrReplaceRoleCommand(CreateOrReplaceRolePayload Payload, Guid? Id) : ICommand<CreateOrReplaceRoleResult>;

internal sealed class CreateOrReplaceRoleCommandHandler : ICommandHandler<CreateOrReplaceRoleCommand, CreateOrReplaceRoleResult>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly IRoleManager _roleManager;
  private readonly IRoleQuerier _roleQuerier;
  private readonly IRoleRepository _roleRepository;

  public CreateOrReplaceRoleCommandHandler(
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

  public async Task<CreateOrReplaceRoleResult> HandleAsync(CreateOrReplaceRoleCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceRolePayload payload = command.Payload;
    new CreateOrReplaceRoleValidator(_applicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    RoleId roleId = RoleId.NewId(_applicationContext.RealmId);
    Role? role = null;
    if (command.Id.HasValue)
    {
      roleId = new(_applicationContext.RealmId, command.Id.Value);
      role = await _roleRepository.LoadAsync(roleId, cancellationToken);
    }

    UniqueName uniqueName = new(_applicationContext.UniqueNameSettings, payload.UniqueName);

    bool created = false;
    if (role is null)
    {
      await _permissionService.CheckAsync(Actions.CreateRole, cancellationToken);

      role = new Role(roleId, uniqueName, _applicationContext.Timestamp, _applicationContext.ActingParty);
      created = true;
    }
    else
    {
      await _permissionService.CheckAsync(Actions.Update, role, cancellationToken);

      role.SetUniqueName(uniqueName, _applicationContext.Timestamp, _applicationContext.ActingParty);
    }

    role.Update(
      new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName)),
      new Optional<Description>(Description.TryCreate(payload.Description)),
      CustomAttributesHelper.ToDictionary(payload.CustomAttributes),
      _applicationContext.Timestamp,
      _applicationContext.ActingParty);

    await _roleManager.SaveAsync(role, cancellationToken);

    RoleDto dto = await _roleQuerier.ReadAsync(role, cancellationToken);
    return new CreateOrReplaceRoleResult(dto, created);
  }
}
