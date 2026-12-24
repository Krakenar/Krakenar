using Krakenar.Contracts;
using Krakenar.Contracts.Tokens;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Tokens.Commands;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Tokens;

public class TokenService : ITokenService
{
  public static void Register(IServiceCollection services)
  {
    services.AddTransient<ITokenService, TokenService>();
    services.AddTransient<ICommandHandler<CreateTokenCommand, CreatedToken>, CreateTokenCommandHandler>();
    services.AddTransient<ICommandHandler<ValidateTokenCommand, ValidatedToken>, ValidateTokenCommandHandler>();
  }

  protected virtual ICommandBus CommandBus { get; }

  public TokenService(ICommandBus commandBus)
  {
    CommandBus = commandBus;
  }

  public virtual async Task<CreatedToken> CreateAsync(CreateTokenPayload payload, IRequestOptions? options)
  {
    CreateTokenCommand command = new(payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }

  public virtual async Task<ValidatedToken> ValidateAsync(ValidateTokenPayload payload, IRequestOptions? options)
  {
    ValidateTokenCommand command = new(payload);
    return await CommandBus.ExecuteAsync(command, options?.CancellationToken ?? default);
  }
}
