using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Roles.Commands;
using Krakenar.Core.Roles.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Roles;

public class RoleService : IRoleService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IRoleService, RoleService>();
    services.AddTransient<IRoleManager, RoleManager>();
    services.AddTransient<ICommandHandler<CreateOrReplaceRoleCommand, CreateOrReplaceRoleResult>, CreateOrReplaceRoleCommandHandler>();
    services.AddTransient<ICommandHandler<DeleteRoleCommand, RoleDto>, DeleteRoleCommandHandler>();
    services.AddTransient<ICommandHandler<UpdateRoleCommand, RoleDto>, UpdateRoleCommandHandler>();
    services.AddTransient<IQueryHandler<ReadRoleQuery, RoleDto?>, ReadRoleQueryHandler>();
    services.AddTransient<IQueryHandler<SearchRolesQuery, SearchResults<RoleDto>>, SearchRolesQueryHandler>();
  }

  protected virtual ICommandBus CommandBus { get; }
  protected virtual IQueryBus QueryBus { get; }

  public RoleService(ICommandBus commandBus, IQueryBus queryBus)
  {
    CommandBus = commandBus;
    QueryBus = queryBus;
  }

  public virtual async Task<CreateOrReplaceRoleResult> CreateOrReplaceAsync(CreateOrReplaceRolePayload payload, Guid? id, IRequestOptions? options)
  {
    CreateOrReplaceRoleCommand command = new(payload, id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<RoleDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    DeleteRoleCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<RoleDto?> ReadAsync(Guid? id, string? uniqueName, IRequestOptions? options)
  {
    ReadRoleQuery query = new(id, uniqueName);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<SearchResults<RoleDto>> SearchAsync(SearchRolesPayload payload, IRequestOptions? options)
  {
    SearchRolesQuery query = new(payload);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<RoleDto> UpdateAsync(Guid id, UpdateRolePayload payload, IRequestOptions? options)
  {
    UpdateRoleCommand command = new(id, payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }
}
