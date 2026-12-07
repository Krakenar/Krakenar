using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Core.Permissions;
using Krakenar.Core.Roles.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Roles.Commands;

public record UpdateRoleCommand(Guid Id, UpdateRolePayload Payload) : ICommand<RoleDto>;

public class UpdateRoleCommandHandler : ICommandHandler<UpdateRoleCommand, RoleDto>
{
  protected virtual IApplicationContext ApplicationContext { get; }
  protected virtual IPermissionService PermissionService { get; }
  protected virtual IRoleManager RoleManager { get; }
  protected virtual IRoleQuerier RoleQuerier { get; }
  protected virtual IRoleRepository RoleRepository { get; }

  public UpdateRoleCommandHandler(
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

  public virtual async Task<RoleDto> HandleAsync(UpdateRoleCommand command, CancellationToken cancellationToken)
  {
    UpdateRolePayload payload = command.Payload;
    new UpdateRoleValidator(ApplicationContext.UniqueNameSettings).ValidateAndThrow(payload);

    Role role = await RoleRepository.LoadAsync(command.Id, cancellationToken)
      ?? throw new EntityNotFoundException(ApplicationContext.Realm?.Id, Role.EntityType, command.Id, nameof(command.Id));
    await PermissionService.CheckAsync(Actions.Update, role, cancellationToken);

    if (!string.IsNullOrWhiteSpace(payload.UniqueName))
    {
      UniqueName uniqueName = new(ApplicationContext.UniqueNameSettings, payload.UniqueName);
      role.SetUniqueName(uniqueName, changedOn: null, ApplicationContext.Party);
    }
    role.Update(
      payload.DisplayName is null ? null : new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName.Value)),
      payload.Description is null ? null : new Optional<Description>(Description.TryCreate(payload.Description.Value)),
      payload.CustomAttributes?.ToValueObjects(),
      updatedOn: null,
      ApplicationContext.Party);

    await RoleManager.EnsureUniqueAsync(role, cancellationToken);

    RoleRepository.Update(role);

    await ApplicationContext.SaveChangesAsync(cancellationToken);

    return await RoleQuerier.ReadAsync(role, cancellationToken);
  }
}
