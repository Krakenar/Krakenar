using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Contacts;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Permissions;
using Krakenar.Core.Senders.Settings;
using Krakenar.Core.Senders.Validators;

namespace Krakenar.Core.Senders.Commands;

public sealed record CreateOrReplaceSenderCommand(CreateOrReplaceSenderPayload Payload, Guid? Id) : ICommand<CreateOrReplaceSenderResult>;

internal sealed class CreateOrReplaceSenderCommandHandler : ICommandHandler<CreateOrReplaceSenderCommand, CreateOrReplaceSenderResult>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IPermissionService _permissionService;
  private readonly ISenderManager _senderManager;
  private readonly ISenderQuerier _senderQuerier;
  private readonly ISenderRepository _senderRepository;

  public CreateOrReplaceSenderCommandHandler(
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

  public async Task<CreateOrReplaceSenderResult> HandleAsync(CreateOrReplaceSenderCommand command, CancellationToken cancellationToken)
  {
    CreateOrReplaceSenderPayload payload = command.Payload;
    new CreateOrReplaceSenderValidator().ValidateAndThrow(payload);

    SenderId senderId = SenderId.NewId(_applicationContext.RealmId);
    Sender? sender = null;
    if (command.Id.HasValue)
    {
      senderId = new SenderId(_applicationContext.RealmId, command.Id.Value);
      sender = await _senderRepository.LoadAsync(senderId, cancellationToken);
    }

    Email? email = Email.TryCreate(payload.Email);
    Phone? phone = Phone.TryCreate(payload.Phone);
    SenderSettings settings = GetSettings(payload);

    bool created = false;
    if (sender is null)
    {
      await _permissionService.CheckAsync(Actions.CreateSender, cancellationToken);

      if (email is not null)
      {
        bool isDefault = !await _senderQuerier.DefaultExistsAsync(SenderKind.Email, cancellationToken);
        sender = new Sender(senderId, email, settings, isDefault, _applicationContext.Timestamp, _applicationContext.Party);
      }
      else if (phone is not null)
      {
        bool isDefault = !await _senderQuerier.DefaultExistsAsync(SenderKind.Phone, cancellationToken);
        sender = new Sender(senderId, phone, settings, isDefault, _applicationContext.Timestamp, _applicationContext.Party);
      }
      else
      {
        throw new InvalidOperationException("The sender kind could not be resolved.");
      }

      created = true;
    }
    else
    {
      new CreateOrReplaceSenderValidator(sender).ValidateAndThrow(payload);

      await _permissionService.CheckAsync(Actions.Update, sender, cancellationToken);

      if (email is not null)
      {
        sender.SetEmail(email, _applicationContext.Timestamp, _applicationContext.Party);
      }
      if (phone is not null)
      {
        sender.SetPhone(phone, _applicationContext.Timestamp, _applicationContext.Party);
      }

      sender.SetSettings(settings, _applicationContext.Timestamp, _applicationContext.Party);
    }

    sender.Update(
      new Optional<DisplayName>(DisplayName.TryCreate(payload.DisplayName)),
      new Optional<Description>(Description.TryCreate(payload.Description)),
      _applicationContext.Timestamp,
      _applicationContext.Party);

    await _senderRepository.SaveAsync(sender, cancellationToken);

    SenderDto dto = await _senderQuerier.ReadAsync(sender, cancellationToken);
    return new CreateOrReplaceSenderResult(dto, created);
  }

  private SenderSettings GetSettings(CreateOrReplaceSenderPayload payload)
  {
    List<SenderSettings> settings = new(capacity: 4);
    if (payload.Mailgun is not null)
    {
      settings.Add(_senderManager.CreateMailgunSettings(payload.Mailgun));
    }
    if (payload.SendGrid is not null)
    {
      settings.Add(_senderManager.CreateSendGridSettings(payload.SendGrid));
    }
    if (payload.SmtpProvider is not null)
    {
      settings.Add(_senderManager.CreateSmtpProviderSettings(payload.SmtpProvider));
    }
    if (payload.Twilio is not null)
    {
      settings.Add(_senderManager.CreateTwilioSettings(payload.Twilio));
    }
    return settings.Single();
  }
}
