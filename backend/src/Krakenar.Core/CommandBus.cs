using FluentValidation;
using Krakenar.Core.Permissions;
using Logitar.CQRS;

namespace Krakenar.Core;

public class CommandBus : Logitar.CQRS.CommandBus
{
  public CommandBus(IServiceProvider serviceProvider) : base(serviceProvider)
  {
  }

  protected override bool ShouldRetry<TResult>(ICommand<TResult> command, Exception exception)
    => exception is not ConflictException
    && exception is not DomainException
    && exception is not EntityNotFoundException
    && exception is not PermissionDeniedException
    && exception is not UnauthorizedException
    && exception is not ValidationException; // TODO(fpion): SecurityTokenArgumentException, SecurityTokenException and other token exceptions
}
