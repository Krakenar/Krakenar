using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Core.Permissions;
using Krakenar.Core.Roles.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Roles.Commands;

public record CreateOrReplaceRoleCommand(CreateOrReplaceRolePayload Payload, Guid? Id) : ICommand<CreateOrReplaceRoleResult>;

public class CreateOrReplaceRoleCommandHandler : ICommandHandler<CreateOrReplaceRoleCommand, CreateOrReplaceRoleResult>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual IRoleManager RoleManager { get; }
  protected virtual IRoleQuerier RoleQuerier { get; }
  protected virtual IRoleRepository RoleRepository { get; }

  public CreateOrReplaceRoleCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    IRoleManager roleManager,
    IRoleQuerier roleQuerier,
    IRoleRepository roleRepository)
  {
    ApplicationContext = applicationContext;
    PermissionService = permissionService;
    RoleManager = roleManager;
    RoleQuerier = roleQuerier;
    RoleRepository = roleRepository;
  }

  public virtual async Task<CreateOrReplaceRoleResult> HandleAsync(CreateOrReplaceRoleCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceRolePayload payload = command.Payload;
    new CreateOrReplaceRoleValidator(ApplicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    Role? role = command.Id.HasValue
      ? await RoleRepository.LoadAsync(command.Id.Value, cancellationToken)
      : null;
    UniqueName uniqueName = new(ApplicationContext.UniqueNameSettings, payload.UniqueName);

    bool created = false;
    if (role is null)
    {
      await PermissionService.CheckAsync(Actions.CreateRole, cancellationToken);

      role = new Role(uniqueName, ApplicationContext.Realm, command.Id, createdOn: null, ApplicationContext.Party);
      created = true;
    }
    else
    {
      await PermissionService.CheckAsync(Actions.Update, role, cancellationToken);

      role.SetUniqueName(uniqueName, changedOn: null, ApplicationContext.Party);
    }

    role.Update(
      new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName)),
      new Optional<Description>(Description.TryCreate(payload.Description)),
      payload.CustomAttributes.ToValueObjects(),
      updatedOn: null,
      ApplicationContext.Party);

    await RoleManager.EnsureUniqueAsync(role, cancellationToken);

    if (created)
    {
      RoleRepository.Add(role);
    }
    else
    {
      RoleRepository.Update(role);
    }

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    RoleDto dto = await RoleQuerier.ReadAsync(role, cancellationToken);
    return new CreateOrReplaceRoleResult(dto, created);
  }
}
