using Krakenar.Contracts.Senders;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Senders.Commands;

public sealed record DeleteSenderCommand(Guid Id) : ICommand<SenderDto>;

internal sealed class DeleteSenderCommandHandler : ICommandHandler<DeleteSenderCommand, SenderDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly ISenderQuerier _senderQuerier;
  private readonly ISenderRepository _senderRepository;

  public DeleteSenderCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    ISenderQuerier senderQuerier,
    ISenderRepository senderRepository)
  {
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _senderQuerier = senderQuerier;
    _senderRepository = senderRepository;
  }

  public async Task<SenderDto> HandleAsync(DeleteSenderCommand command, CancellationToken cancellationToken)
  {
    SenderId senderId = new(_applicationContext.RealmId, command.Id);
    Sender sender = await _senderRepository.LoadAsync(senderId, cancellationToken)
      ?? throw new EntityNotFoundException(senderId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.Delete, sender, cancellationToken);

    if (sender.IsDefault && await _senderQuerier.CountAsync(sender.Kind, cancellationToken) > 1)
    {
      throw new CannotDeleteDefaultSenderException(sender);
    }

    SenderDto dto = await _senderQuerier.ReadAsync(sender, cancellationToken);

    sender.Delete(_applicationContext.Timestamp, _applicationContext.Party);
    await _senderRepository.SaveAsync(sender, cancellationToken);

    return dto;
  }
}
