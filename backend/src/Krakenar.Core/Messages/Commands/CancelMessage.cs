using Krakenar.Contracts.Messages;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Messages.Commands;

public sealed record CancelMessageCommand(Guid Id) : ICommand<MessageDto>;

internal sealed class CancelMessageCommandHandler : ICommandHandler<CancelMessageCommand, MessageDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IMessageQuerier _messageQuerier;
  private readonly IMessageRepository _messageRepository;
  private readonly IPermissionService _permissionService;

  public CancelMessageCommandHandler(
    IApplicationContext applicationContext,
    IMessageQuerier messageQuerier,
    IMessageRepository messageRepository,
    IPermissionService permissionService)
  {
    _applicationContext = applicationContext;
    _messageQuerier = messageQuerier;
    _messageRepository = messageRepository;
    _permissionService = permissionService;
  }

  public async Task<MessageDto> HandleAsync(CancelMessageCommand command, CancellationToken cancellationToken)
  {
    MessageId messageId = new(_applicationContext.RealmId, command.Id);
    Message message = await _messageRepository.LoadAsync(messageId, cancellationToken)
      ?? throw new EntityNotFoundException(messageId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Cancel, message, cancellationToken);

    message.Cancel(_applicationContext.Timestamp, _applicationContext.Party);
    await _messageRepository.SaveAsync(message, cancellationToken);

    return await _messageQuerier.ReadAsync(message, cancellationToken);
  }
}
