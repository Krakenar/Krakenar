using Krakenar.Contracts;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Search;
using Krakenar.Core.ApiKeys.Commands;
using Krakenar.Core.ApiKeys.Queries;
using Krakenar.Core.Cqrs;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.ApiKeys;

public class ApiKeyService : IApiKeyService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IApiKeyService, ApiKeyService>();
    services.AddTransient<ICommandHandler<AssignApiKeyRoleCommand, ApiKeyDto>, AssignApiKeyRoleCommandHandler>();
    services.AddTransient<ICommandHandler<AuthenticateApiKeyCommand, ApiKeyDto>, AuthenticateApiKeyCommandHandler>();
    services.AddTransient<ICommandHandler<CreateOrReplaceApiKeyCommand, CreateOrReplaceApiKeyResult>, CreateOrReplaceApiKeyCommandHandler>();
    services.AddTransient<ICommandHandler<DeleteApiKeyCommand, ApiKeyDto>, DeleteApiKeyCommandHandler>();
    services.AddTransient<ICommandHandler<UnassignApiKeyRoleCommand, ApiKeyDto>, UnassignApiKeyRoleCommandHandler>();
    services.AddTransient<ICommandHandler<UpdateApiKeyCommand, ApiKeyDto>, UpdateApiKeyCommandHandler>();
    services.AddTransient<IQueryHandler<ReadApiKeyQuery, ApiKeyDto?>, ReadApiKeyQueryHandler>();
    services.AddTransient<IQueryHandler<SearchApiKeysQuery, SearchResults<ApiKeyDto>>, SearchApiKeysQueryHandler>();
  }

  protected virtual ICommandBus CommandBus { get; }
  protected virtual IQueryBus QueryBus { get; }

  public ApiKeyService(ICommandBus commandBus, IQueryBus queryBus)
  {
    CommandBus = commandBus;
    QueryBus = queryBus;
  }

  public virtual async Task<ApiKeyDto> AssignRoleAsync(Guid id, string role, IRequestOptions? options)
  {
    AssignApiKeyRoleCommand command = new(id, role);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<ApiKeyDto> AuthenticateAsync(AuthenticateApiKeyPayload payload, IRequestOptions? options)
  {
    AuthenticateApiKeyCommand command = new(payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<CreateOrReplaceApiKeyResult> CreateOrReplaceAsync(CreateOrReplaceApiKeyPayload payload, Guid? id, IRequestOptions? options)
  {
    CreateOrReplaceApiKeyCommand command = new(payload, id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<ApiKeyDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    DeleteApiKeyCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<ApiKeyDto?> ReadAsync(Guid id, IRequestOptions? options)
  {
    ReadApiKeyQuery query = new(id);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<SearchResults<ApiKeyDto>> SearchAsync(SearchApiKeysPayload payload, IRequestOptions? options)
  {
    SearchApiKeysQuery query = new(payload);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<ApiKeyDto> UnassignRoleAsync(Guid id, string role, IRequestOptions? options)
  {
    UnassignApiKeyRoleCommand command = new(id, role);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<ApiKeyDto> UpdateAsync(Guid id, UpdateApiKeyPayload payload, IRequestOptions? options)
  {
    UpdateApiKeyCommand command = new(id, payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }
}
