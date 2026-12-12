using FluentValidation;
using Krakenar.Contracts.Messages;
using Krakenar.Core.Messages.Validators;
using Krakenar.Core.Senders;
using Krakenar.Core.Templates;
using Logitar.CQRS;

namespace Krakenar.Core.Messages.Commands;

public sealed record SendMessageCommand(SendMessagePayload Payload) : ICommand<SendMessageResult>;

internal sealed class SendMessageCommandHandler : ICommandHandler<SendMessageCommand, SendMessageResult>
{
  private readonly IApplicationContext _applicationContext;
  private readonly ISenderManager _senderManager;
  private readonly ITemplateManager _templateManager;

  public SendMessageCommandHandler(IApplicationContext applicationContext, ISenderManager senderManager, ITemplateManager templateManager)
  {
    _applicationContext = applicationContext;
    _senderManager = senderManager;
    _templateManager = templateManager;
  }

  public async Task<SendMessageResult> HandleAsync(SendMessageCommand command, CancellationToken cancellationToken)
  {
    SendMessagePayload payload = command.Payload;
    new SendMessageValidator().ValidateAndThrow(payload);

    Sender sender = await _senderManager.FindAsync(payload.Sender, nameof(payload.Sender), cancellationToken);
    Template template = await _templateManager.FindAsync(payload.Template, nameof(payload.Template), cancellationToken);
    // TODO(fpion): template content type must be compatible with sender kind

    // TODO(fpion): recipients
    // TODO(fpion): validate recipient/user contact against sender kind

    // TODO(fpion): languages

    Dictionary<Identifier, VariableValue> variables = new(capacity: payload.Variables.Count);
    foreach (VariableDto variable in payload.Variables)
    {
      Identifier key = new(variable.Key);
      VariableValue value = new(variable.Value);
      variables[key] = value;
    }

    throw new NotImplementedException();
  }
}
