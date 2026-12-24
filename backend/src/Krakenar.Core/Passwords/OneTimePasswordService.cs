using Krakenar.Contracts;
using Krakenar.Contracts.Passwords;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Passwords.Commands;
using Krakenar.Core.Passwords.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Passwords;

public class OneTimePasswordService : IOneTimePasswordService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<IOneTimePasswordService, OneTimePasswordService>();
    services.AddTransient<ICommandHandler<CreateOneTimePasswordCommand, OneTimePasswordDto>, CreateOneTimePasswordCommandHandler>();
    services.AddTransient<ICommandHandler<ValidateOneTimePasswordCommand, OneTimePasswordDto>, ValidateOneTimePasswordCommandHandler>();
    services.AddTransient<IQueryHandler<ReadOneTimePasswordQuery, OneTimePasswordDto?>, ReadOneTimePasswordQueryHandler>();
  }

  protected virtual ICommandBus CommandBus { get; }
  protected virtual IQueryBus QueryBus { get; }

  public OneTimePasswordService(ICommandBus commandBus, IQueryBus queryBus)
  {
    CommandBus = commandBus;
    QueryBus = queryBus;
  }

  public virtual async Task<OneTimePasswordDto> CreateAsync(CreateOneTimePasswordPayload payload, IRequestOptions? options)
  {
    CreateOneTimePasswordCommand command = new(payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<OneTimePasswordDto?> ReadAsync(Guid id, IRequestOptions? options)
  {
    ReadOneTimePasswordQuery query = new(id);
    return await QueryBus.ExecuteAsync(query, options?.CancellationToken ?? default);
  }

  public virtual async Task<OneTimePasswordDto> ValidateAsync(Guid id, ValidateOneTimePasswordPayload payload, IRequestOptions? options)
  {
    ValidateOneTimePasswordCommand command = new(id, payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }
}
