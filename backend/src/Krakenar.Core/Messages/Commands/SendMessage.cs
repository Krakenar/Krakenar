using FluentValidation;
using Krakenar.Contracts.Messages;
using Krakenar.Core.Contacts;
using Krakenar.Core.Messages.Validators;
using Krakenar.Core.Senders;
using Krakenar.Core.Templates;
using Krakenar.Core.Users;
using Logitar.CQRS;

namespace Krakenar.Core.Messages.Commands;

public sealed record SendMessageCommand(SendMessagePayload Payload) : ICommand<SendMessageResult>;

internal sealed class SendMessageCommandHandler : ICommandHandler<SendMessageCommand, SendMessageResult>
{
  private readonly IApplicationContext _applicationContext;
  private readonly ISenderManager _senderManager;
  private readonly ITemplateManager _templateManager;
  private readonly IUserRepository _userRepository;

  public SendMessageCommandHandler(
    IApplicationContext applicationContext,
    ISenderManager senderManager,
    ITemplateManager templateManager,
    IUserRepository userRepository)
  {
    _applicationContext = applicationContext;
    _senderManager = senderManager;
    _templateManager = templateManager;
    _userRepository = userRepository;
  }

  public async Task<SendMessageResult> HandleAsync(SendMessageCommand command, CancellationToken cancellationToken)
  {
    SendMessagePayload payload = command.Payload;
    new SendMessageValidator().ValidateAndThrow(payload);

    Sender sender = await _senderManager.FindAsync(payload.Sender, nameof(payload.Sender), cancellationToken);

    IReadOnlyCollection<Recipient> recipients = await ResolveRecipientsAsync(payload.Recipients, nameof(payload.Recipients), cancellationToken);

    Template template = await _templateManager.FindAsync(payload.Template, nameof(payload.Template), cancellationToken);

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

  private async Task<IReadOnlyCollection<Recipient>> ResolveRecipientsAsync(IEnumerable<RecipientPayload> payloads, string propertyName, CancellationToken cancellationToken)
  {
    int capacity = payloads.Count();

    HashSet<UserId> userIds = new(capacity);
    foreach (RecipientPayload payload in payloads)
    {
      if (payload.UserId.HasValue)
      {
        userIds.Add(new UserId(_applicationContext.RealmId, payload.UserId.Value));
      }
    }
    Dictionary<UserId, User> users = userIds.Count > 0
      ? (await _userRepository.LoadAsync(userIds, cancellationToken)).ToDictionary(x => x.Id, x => x)
      : [];

    List<Recipient> recipients = new(capacity);
    foreach (RecipientPayload payload in payloads)
    {
      if (payload.UserId.HasValue)
      {
        UserId userId = new(_applicationContext.RealmId, payload.UserId.Value);
        User user = users.GetValueOrDefault(userId) ?? throw new EntityNotFoundException(userId, propertyName);
        recipients.Add(Recipient.Create(user, payload.Type));
      }
      else
      {
        Recipient recipient = new(payload.Type, Email.TryCreate(payload.Email), Phone.TryCreate(payload.Phone), DisplayName.TryCreate(payload.DisplayName));
        recipients.Add(recipient);
      }
    }
    return recipients.AsReadOnly();
  }
}
