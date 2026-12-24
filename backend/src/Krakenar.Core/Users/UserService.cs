using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Users;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Users.Commands;
using Krakenar.Core.Users.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Users;

public class UserService : IUserService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IUserService, UserService>();
    services.AddTransient<IUserManager, UserManager>();
    services.AddTransient<ICommandHandler<AssignUserRoleCommand, UserDto>, AssignUserRoleCommandHandler>();
    services.AddTransient<ICommandHandler<AuthenticateUserCommand, UserDto>, AuthenticateUserCommandHandler>();
    services.AddTransient<ICommandHandler<ChangeUserPasswordCommand, UserDto>, ChangeUserPasswordCommandHandler>();
    services.AddTransient<ICommandHandler<CreateOrReplaceUserCommand, CreateOrReplaceUserResult>, CreateOrReplaceUserCommandHandler>();
    services.AddTransient<ICommandHandler<DeleteUserCommand, UserDto>, DeleteUserCommandHandler>();
    services.AddTransient<ICommandHandler<DisableUserCommand, UserDto>, DisableUserCommandHandler>();
    services.AddTransient<ICommandHandler<EnableUserCommand, UserDto>, EnableUserCommandHandler>();
    services.AddTransient<ICommandHandler<RemoveUserIdentifierCommand, UserDto>, RemoveUserIdentifierCommandHandler>();
    services.AddTransient<ICommandHandler<ResetUserPasswordCommand, UserDto>, ResetUserPasswordCommandHandler>();
    services.AddTransient<ICommandHandler<SaveUserIdentifierCommand, UserDto>, SaveUserIdentifierCommandHandler>();
    services.AddTransient<ICommandHandler<SignOutUserCommand, UserDto>, SignOutUserCommandHandler>();
    services.AddTransient<ICommandHandler<UnassignUserRoleCommand, UserDto>, UnassignUserRoleCommandHandler>();
    services.AddTransient<ICommandHandler<UpdateUserCommand, UserDto>, UpdateUserCommandHandler>();
    services.AddTransient<IQueryHandler<ReadUserQuery, UserDto?>, ReadUserQueryHandler>();
    services.AddTransient<IQueryHandler<SearchUsersQuery, SearchResults<UserDto>>, SearchUsersQueryHandler>();
  }

  protected virtual ICommandBus CommandBus { get; }
  protected virtual IQueryBus QueryBus { get; }

  public UserService(ICommandBus commandBus, IQueryBus queryBus)
  {
    CommandBus = commandBus;
    QueryBus = queryBus;
  }

  public virtual async Task<UserDto> AssignRoleAsync(Guid id, string role, IRequestOptions? options)
  {
    AssignUserRoleCommand command = new(id, role);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<UserDto> AuthenticateAsync(AuthenticateUserPayload payload, IRequestOptions? options)
  {
    AuthenticateUserCommand command = new(payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<UserDto> ChangePasswordAsync(Guid id, ChangeUserPasswordPayload payload, IRequestOptions? options)
  {
    ChangeUserPasswordCommand command = new(id, payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<CreateOrReplaceUserResult> CreateOrReplaceAsync(CreateOrReplaceUserPayload payload, Guid? id, IRequestOptions? options)
  {
    CreateOrReplaceUserCommand command = new(payload, id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<UserDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    DeleteUserCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<UserDto> DisableAsync(Guid id, IRequestOptions? options)
  {
    DisableUserCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<UserDto> EnableAsync(Guid id, IRequestOptions? options)
  {
    EnableUserCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<UserDto?> ReadAsync(Guid? id, string? uniqueName, CustomIdentifierDto? customIdentifier, IRequestOptions? options)
  {
    ReadUserQuery query = new(id, uniqueName, customIdentifier);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<UserDto> RemoveIdentifierAsync(Guid id, string key, IRequestOptions? options)
  {
    RemoveUserIdentifierCommand command = new(id, key);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<UserDto> ResetPasswordAsync(Guid id, ResetUserPasswordPayload payload, IRequestOptions? options)
  {
    ResetUserPasswordCommand command = new(id, payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<UserDto> SaveIdentifierAsync(Guid id, string key, SaveUserIdentifierPayload payload, IRequestOptions? options)
  {
    SaveUserIdentifierCommand command = new(id, key, payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<SearchResults<UserDto>> SearchAsync(SearchUsersPayload payload, IRequestOptions? options)
  {
    SearchUsersQuery query = new(payload);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<UserDto> SignOutAsync(Guid id, IRequestOptions? options)
  {
    SignOutUserCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<UserDto> UnassignAsync(Guid id, string role, IRequestOptions? options)
  {
    UnassignUserRoleCommand command = new(id, role);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<UserDto> UpdateAsync(Guid id, UpdateUserPayload payload, IRequestOptions? options)
  {
    UpdateUserCommand command = new(id, payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }
}
