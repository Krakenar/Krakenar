using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Contacts;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;
using Krakenar.Core.Senders.Settings;
using Krakenar.Core.Senders.Validators;

namespace Krakenar.Core.Senders.Commands;

public sealed record UpdateSenderCommand(Guid Id, UpdateSenderPayload Payload) : ICommand<SenderDto>;

internal sealed class UpdateSenderCommandHandler : ICommandHandler<UpdateSenderCommand, SenderDto>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly ISenderManager _senderManager;
  private readonly ISenderQuerier _senderQuerier;
  private readonly ISenderRepository _senderRepository;

  public UpdateSenderCommandHandler(
    IApplicationContext applicationContext,
    IPermissionService permissionService,
    ISenderManager senderManager,
    ISenderQuerier senderQuerier,
    ISenderRepository senderRepository)
  {
    _applicationContext = applicationContext;
    _permissionService = permissionService;
    _senderManager = senderManager;
    _senderQuerier = senderQuerier;
    _senderRepository = senderRepository;
  }

  public async Task<SenderDto> HandleAsync(UpdateSenderCommand command, CancellationToken cancellationToken)
  {
    UpdateSenderPayload payload = command.Payload;
    new UpdateSenderValidator().ValidateAndThrow(payload);

    SenderId senderId = new(_applicationContext.RealmId, command.Id);
    Sender sender = await _senderRepository.LoadAsync(senderId, cancellationToken)
      ?? throw new EntityNotFoundException(senderId, nameof(command.Id));
    new UpdateSenderValidator(sender).ValidateAndThrow(payload);
    await _permissionService.CheckAsync(Actions.Update, sender, cancellationToken);

    Email? email = Email.TryCreate(payload.Email);
    if (email is not null)
    {
      sender.SetEmail(email, _applicationContext.Timestamp, _applicationContext.Party);
    }

    Phone? phone = Phone.TryCreate(payload.Phone);
    if (phone is not null)
    {
      sender.SetPhone(phone, _applicationContext.Timestamp, _applicationContext.Party);
    }

    sender.Update(
      payload.DisplayName is null ? null : new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName.Value)),
      payload.Description is null ? null : new Optional<Description>(Description.TryCreate(payload.Description.Value)),
      _applicationContext.Timestamp,
      _applicationContext.Party);

    SetSettings(sender, payload);

    await _senderRepository.SaveAsync(sender, cancellationToken);

    return await _senderQuerier.ReadAsync(sender, cancellationToken);
  }

  private void SetSettings(Sender sender, UpdateSenderPayload payload)
  {
    if (payload.Mailgun is not null)
    {
      MailgunSettings settings = _senderManager.CreateMailgunSettings(payload.Mailgun);
      sender.SetSettings(settings, _applicationContext.Timestamp, _applicationContext.Party);
    }
    if (payload.SendGrid is not null)
    {
      SendGridSettings settings = _senderManager.CreateSendGridSettings(payload.SendGrid);
      sender.SetSettings(settings, _applicationContext.Timestamp, _applicationContext.Party);
    }
    if (payload.SmtpProvider is not null)
    {
      SmtpProviderSettings settings = _senderManager.CreateSmtpProviderSettings(payload.SmtpProvider);
      sender.SetSettings(settings, _applicationContext.Timestamp, _applicationContext.Party);
    }
    if (payload.Twilio is not null)
    {
      TwilioSettings settings = _senderManager.CreateTwilioSettings(payload.Twilio);
      sender.SetSettings(settings, _applicationContext.Timestamp, _applicationContext.Party);
    }
  }
}
