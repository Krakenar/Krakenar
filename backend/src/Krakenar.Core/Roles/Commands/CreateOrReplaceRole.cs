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

    Role? role = command.Id.HasValue
      ? await _roleRepository.LoadAsync(command.Id.Value, cancellationToken)
      : null;
    UniqueName uniqueName = new(_applicationContext.UniqueNameSettings, payload.UniqueName);

    bool created = false;
    if (role is null)
    {
      await _permissionService.CheckAsync(Actions.CreateRole, cancellationToken);

      role = new Role(uniqueName, _applicationContext.Realm, command.Id, createdOn: null, _applicationContext.Party);
      created = true;
    }
    else
    {
      await _permissionService.CheckAsync(Actions.Update, role, cancellationToken);

      role.SetUniqueName(uniqueName, changedOn: null, _applicationContext.Party);
    }

    role.Update(
      new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName)),
      new Optional<Description>(Description.TryCreate(payload.Description)),
      payload.CustomAttributes.ToValueObjects(),
      updatedOn: null,
      _applicationContext.Party);

    await _roleManager.EnsureUniqueAsync(role, cancellationToken);

    if (created)
    {
      _roleRepository.Add(role);
    }
    else
    {
      _roleRepository.Update(role);
    }

    await _applicationContext.SaveChangesAsync(cancellationToken);

    RoleDto dto = await _roleQuerier.ReadAsync(role, cancellationToken);
    return new CreateOrReplaceRoleResult(dto, created);
  }
}
