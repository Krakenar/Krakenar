using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Sessions;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Sessions.Commands;
using Krakenar.Core.Sessions.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Sessions;

public class SessionService : ISessionService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<ISessionService, SessionService>();
    services.AddTransient<ICommandHandler<CreateSessionCommand, SessionDto>, CreateSessionCommandHandler>();
    services.AddTransient<ICommandHandler<RenewSessionCommand, SessionDto>, RenewSessionCommandHandler>();
    services.AddTransient<ICommandHandler<SignInSessionCommand, SessionDto>, SignInSessionCommandHandler>();
    services.AddTransient<ICommandHandler<SignOutSessionCommand, SessionDto>, SignOutSessionCommandHandler>();
    services.AddTransient<IQueryHandler<ReadSessionQuery, SessionDto?>, ReadSessionQueryHandler>();
    services.AddTransient<IQueryHandler<SearchSessionsQuery, SearchResults<SessionDto>>, SearchSessionsQueryHandler>();
  }

  protected virtual ICommandBus CommandBus { get; }
  protected virtual IQueryBus QueryBus { get; }

  public SessionService(ICommandBus commandBus, IQueryBus queryBus)
  {
    CommandBus = commandBus;
    QueryBus = queryBus;
  }

  public virtual async Task<SessionDto> CreateAsync(CreateSessionPayload payload, IRequestOptions? options)
  {
    CreateSessionCommand command = new(payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<SessionDto?> ReadAsync(Guid id, IRequestOptions? options)
  {
    ReadSessionQuery query = new(id);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<SessionDto> RenewAsync(RenewSessionPayload payload, IRequestOptions? options)
  {
    RenewSessionCommand command = new(payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<SearchResults<SessionDto>> SearchAsync(SearchSessionsPayload payload, IRequestOptions? options)
  {
    SearchSessionsQuery query = new(payload);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<SessionDto> SignInAsync(SignInSessionPayload payload, IRequestOptions? options)
  {
    SignInSessionCommand command = new(payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<SessionDto> SignOutAsync(Guid id, IRequestOptions? options)
  {
    SignOutSessionCommand command = new(id);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }
}
