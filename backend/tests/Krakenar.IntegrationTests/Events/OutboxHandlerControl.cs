using Krakenar.Core;
using Krakenar.Core.Roles.Events;

namespace Krakenar.Events;

internal sealed class OutboxHandlerControl
{
  public bool ShouldFail { get; set; }
  public string ErrorMessage { get; set; } = "handler failed";
  public List<RoleCreated> Received { get; } = [];

  public void Reset()
  {
    ShouldFail = false;
    ErrorMessage = "handler failed";
    Received.Clear();
  }
}

internal sealed class ControllableRoleCreatedHandler : IEventHandler<RoleCreated>
{
  private readonly OutboxHandlerControl _control;

  public ControllableRoleCreatedHandler(OutboxHandlerControl control)
  {
    _control = control;
  }

  public Task HandleAsync(RoleCreated @event, CancellationToken cancellationToken)
  {
    _control.Received.Add(@event);
    if (_control.ShouldFail)
    {
      throw new InvalidOperationException(_control.ErrorMessage);
    }

    return Task.CompletedTask;
  }
}
