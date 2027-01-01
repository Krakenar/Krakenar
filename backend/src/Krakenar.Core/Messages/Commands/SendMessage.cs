using FluentValidation;
using Krakenar.Contracts.Messages;
using Krakenar.Core.Contacts;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Encryption;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages.Validators;
using Krakenar.Core.Senders;
using Krakenar.Core.Templates;
using Krakenar.Core.Users;

namespace Krakenar.Core.Messages.Commands;

public sealed record SendMessageCommand(SendMessagePayload Payload) : ICommand<SendMessageResult>;

internal sealed class SendMessageCommandHandler : ICommandHandler<SendMessageCommand, SendMessageResult>
{
  private readonly IApplicationContext _applicationContext;
  private readonly IEncryptionManager _encryptionManager;
  private readonly ILanguageRepository _languageRepository;
  private readonly IMessageRepository _messageRepository;
  private readonly ISenderManager _senderManager;
  private readonly ITemplateManager _templateManager;
  private readonly ITemplateRenderer _templateRenderer;
  private readonly IUserRepository _userRepository;

  public SendMessageCommandHandler(
    IApplicationContext applicationContext,
    IEncryptionManager encryptionManager,
    ILanguageRepository languageRepository,
    IMessageRepository messageRepository,
    ISenderManager senderManager,
    ITemplateManager templateManager,
    ITemplateRenderer templateRenderer,
    IUserRepository userRepository)
  {
    _applicationContext = applicationContext;
    _encryptionManager = encryptionManager;
    _languageRepository = languageRepository;
    _messageRepository = messageRepository;
    _senderManager = senderManager;
    _templateManager = templateManager;
    _templateRenderer = templateRenderer;
    _userRepository = userRepository;
  }

  public async Task<SendMessageResult> HandleAsync(SendMessageCommand command, CancellationToken cancellationToken)
  {
    SendMessagePayload payload = command.Payload;
    new SendMessageValidator().ValidateAndThrow(payload);

    Sender sender = await _senderManager.FindAsync(payload.Sender, nameof(payload.Sender), cancellationToken);

    Recipients recipients = await ResolveRecipientsAsync(payload.Recipients, nameof(payload.Recipients), cancellationToken);

    Template template = await _templateManager.FindAsync(payload.Template, nameof(payload.Template), cancellationToken);

    Language defaultLanguage = await _languageRepository.LoadDefaultAsync(cancellationToken);
    Locale? requestedLocale = Locale.TryCreate(payload.Locale);
    IReadOnlyDictionary<Locale, Language> languages = await ResolveLanguagesAsync(defaultLanguage, recipients, payload.IgnoreUserLocale, requestedLocale, cancellationToken);

    int variableCapacity = payload.Variables.Count;
    Dictionary<Identifier, VariableValue> decryptedVariables = new(variableCapacity);
    Dictionary<Identifier, VariableValue> encryptedVariables = new(variableCapacity);
    foreach (KeyValuePair<string, string> variable in payload.Variables)
    {
      Identifier key = new(variable.Key);
      VariableValue decryptedValue = new(variable.Value);
      VariableValue encryptedValue = new(_encryptionManager.Encrypt(variable.Value));
      decryptedVariables[key] = decryptedValue;
      encryptedVariables[key] = encryptedValue;
    }

    List<Message> messages = [];
    foreach (Recipient recipient in recipients.To)
    {
      IReadOnlyCollection<Recipient> messageRecipients = [recipient, .. recipients.CC, .. recipients.Bcc];

      Locale? targetLocale = (payload.IgnoreUserLocale ? null : recipient.User?.Locale) ?? requestedLocale;
      Locale resolvedLocale = targetLocale ?? defaultLanguage.Locale;
      Translator translator = new(languages, defaultLanguage.Locale, targetLocale);

      TemplateContent decryptedBody = await _templateRenderer.RenderAsync(template, resolvedLocale, recipient.User, translator, decryptedVariables, cancellationToken);
      TemplateContent encryptedBody = decryptedBody.Create(_encryptionManager.Encrypt(decryptedBody.Text));
      TemplateSubject? subject = template.Subject is null ? null : new(translator.Translate(template.Subject.Value));

      MessageId messageId = MessageId.NewId(_applicationContext.RealmId);
      Message message = new(
        messageId,
        sender,
        messageRecipients,
        template,
        resolvedLocale,
        encryptedBody,
        payload.IgnoreUserLocale,
        requestedLocale,
        encryptedVariables,
        subject,
        payload.IsDemo,
        payload.IsDryRun,
        payload.ScheduledOn ?? _applicationContext.Timestamp,
        _applicationContext.Timestamp,
        _applicationContext.Party);
      messages.Add(message);
    }
    await _messageRepository.SaveAsync(messages, cancellationToken);

    return new SendMessageResult(messages.Select(message => message.EntityId).OrderBy(id => id));
  }

  private async Task<IReadOnlyDictionary<Locale, Language>> ResolveLanguagesAsync(
    Language defaultLanguage,
    Recipients recipients,
    bool ignoreUserLocale,
    Locale? requestedLocale,
    CancellationToken cancellationToken)
  {
    HashSet<string> locales = new(capacity: 2 * (1 + recipients.To.Count));

    if (requestedLocale is not null)
    {
      locales.Add(requestedLocale.Code);

      Locale? parent = requestedLocale.Parent;
      if (parent is not null)
      {
        locales.Add(parent.Code);
      }
    }

    if (!ignoreUserLocale)
    {
      foreach (Recipient recipient in recipients.To)
      {
        Locale? locale = recipient.User?.Locale;
        if (locale is not null)
        {
          locales.Add(locale.Code);

          Locale? parent = locale.Parent;
          if (parent is not null)
          {
            locales.Add(parent.Code);
          }
        }
      }
    }

    locales.Remove(defaultLanguage.Locale.Code);

    Dictionary<Locale, Language> languagesByLocale = new(capacity: 1 + locales.Count)
    {
      [defaultLanguage.Locale] = defaultLanguage
    };

    IReadOnlyCollection<Language> languages = await _languageRepository.LoadAsync(locales, cancellationToken);
    foreach (Language language in languages)
    {
      languagesByLocale[language.Locale] = language;
    }

    return languagesByLocale.AsReadOnly();
  }

  private async Task<Recipients> ResolveRecipientsAsync(IEnumerable<RecipientPayload> payloads, string propertyName, CancellationToken cancellationToken)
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
    return new Recipients(recipients);
  }
}
