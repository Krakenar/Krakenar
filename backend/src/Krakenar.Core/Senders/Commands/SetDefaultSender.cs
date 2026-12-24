using Krakenar.Contracts.Senders;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;

namespace Krakenar.Core.Senders.Commands;

public sealed record SetDefaultSenderCommand(Guid Id) : ICommand<SenderDto>;

internal sealed class SetDefaultSenderCommandHandler : ICommandHandler<SetDefaultSenderCommand, SenderDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly ISenderQuerier _senderQuerier;
  private readonly ISenderRepository _senderRepository;

  public SetDefaultSenderCommandHandler(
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

  public async Task<SenderDto> HandleAsync(SetDefaultSenderCommand command, CancellationToken cancellationToken)
  {
    SenderId senderId = new(_applicationContext.RealmId, command.Id);
    Sender sender = await _senderRepository.LoadAsync(senderId, cancellationToken)
      ?? throw new EntityNotFoundException(senderId, nameof(command.Id));
    await _permissionService.CheckAsync(Actions.SetDefault, sender, cancellationToken);

    if (!sender.IsDefault)
    {
      List<Sender> senders = new(capacity: 2);

      Sender? defaultSender = await _senderRepository.LoadDefaultAsync(sender.Kind, cancellationToken);
      if (defaultSender is not null)
      {
        defaultSender.SetDefault(false, _applicationContext.Timestamp, _applicationContext.Party);
        senders.Add(defaultSender);
      }

      sender.SetDefault(true, _applicationContext.Timestamp, _applicationContext.Party);
      senders.Add(sender);

      await _senderRepository.SaveAsync(senders, cancellationToken);
    }

    return await _senderQuerier.ReadAsync(sender, cancellationToken);
  }
}
