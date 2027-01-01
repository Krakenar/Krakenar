using FluentValidation;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Messages;
using Krakenar.Core.Actors;
using Krakenar.Core.Contacts;
using Krakenar.Core.Encryption;
using Krakenar.Core.Localization;
using Krakenar.Core.Realms;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;
using Krakenar.Core.Users;
using Moq;

namespace Krakenar.Core.Messages.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class SendMessageCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly DateTime _now = new(2026, 12, 12, 21, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);
  private readonly UniqueNameSettings _uniqueNameSettings = new();
  private readonly Language _defaultLanguage = new(LanguageId.NewId(null), new Locale("en"), isDefault: true);

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IEncryptionManager> _encryptionManager = new();
  private readonly Mock<ILanguageRepository> _languageRepository = new();
  private readonly Mock<IMessageRepository> _messageRepository = new();
  private readonly Mock<ISenderManager> _senderManager = new();
  private readonly Mock<ITemplateManager> _templateManager = new();
  private readonly Mock<ITemplateRenderer> _templateRenderer = new();
  private readonly Mock<IUserRepository> _userRepository = new();

  private readonly SendMessageCommandHandler _handler;

  public SendMessageCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new SendMessageCommandHandler(
      _applicationContext.Object,
      _encryptionManager.Object,
      _languageRepository.Object,
      _messageRepository.Object,
      _senderManager.Object,
      _templateManager.Object,
      _templateRenderer.Object,
      _userRepository.Object);

    _applicationContext.SetupGet(x => x.RealmId).Returns((RealmId?)null);
    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _languageRepository.Setup(x => x.LoadDefaultAsync(_cancellationToken)).ReturnsAsync(_defaultLanguage);
    _languageRepository.Setup(x => x.LoadAsync(It.IsAny<IEnumerable<string>>(), _cancellationToken)).ReturnsAsync([]);
    _encryptionManager.Setup(x => x.Encrypt(It.IsAny<string>())).Returns((string value) => $"enc:{value}");
  }

  [Fact(DisplayName = "HandleAsync: it should create and save one message per To recipient.")]
  public async Task Given_ValidEmailRecipients_When_HandleAsync_Then_MessagesSaved()
  {
    Sender sender = CreateEmailSender();
    Template template = CreateTemplate(subject: "Welcome");
    TemplateContent compiled = TemplateContent.PlainText("Hello Ada");
    List<Message> saved = [];

    SendMessagePayload payload = CreateValidPayload(sender.EntityId.ToString(), template.UniqueName.Value) with
    {
      Recipients =
      [
        new RecipientPayload(new EmailPayload("ada@example.com")),
        new RecipientPayload(new EmailPayload("grace@example.com"), type: RecipientType.CC)
      ],
      Locale = "fr-CA"
    };

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _templateManager.Setup(x => x.FindAsync(payload.Template, nameof(payload.Template), _cancellationToken)).ReturnsAsync(template);
    _templateRenderer.Setup(x => x.RenderAsync(
        template,
        It.IsAny<Locale>(),
        It.IsAny<User?>(),
        It.IsAny<ITranslator>(),
        It.Is<IReadOnlyDictionary<Identifier, VariableValue>>(vars => vars[new Identifier("first_name")].Value == "Ada"),
        _cancellationToken))
      .ReturnsAsync(compiled);
    _messageRepository.Setup(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), _cancellationToken))
      .Callback<IEnumerable<Message>, CancellationToken>((messages, _) => saved.AddRange(messages))
      .Returns(Task.CompletedTask);

    SendMessageResult result = await _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken);

    Assert.Single(saved);
    Message message = Assert.Single(saved);
    Assert.Equal(sender.Id, message.Sender.Id);
    Assert.Equal(2, message.Recipients.Count);
    Assert.Equal(new Locale("fr-CA"), message.ResolvedLocale);
    Assert.Equal(new Locale("fr-CA"), message.RequestedLocale);
    Assert.Equal("enc:Hello Ada", message.Body.Text);
    Assert.Equal("enc:Ada", message.Variables[new Identifier("first_name")].Value);
    Assert.Equal("Welcome", message.Subject?.Value);
    Assert.True(message.IsDemo);
    Assert.False(message.IsDryRun);
    Assert.Equal(_now, message.ScheduledOn);
    Assert.Equal(MessageStatus.Pending, message.Status);
    Assert.Equal(_now, message.CreatedOn);
    Assert.Equal(result.Ids, result.Ids.OrderBy(id => id));
    Assert.Equal(saved.Select(m => m.EntityId).OrderBy(id => id), result.Ids);

    _encryptionManager.Verify(x => x.Encrypt("Ada"), Times.Once);
    _encryptionManager.Verify(x => x.Encrypt("Hello Ada"), Times.Once);
    _messageRepository.Verify(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), _cancellationToken), Times.Once);
    _languageRepository.Verify(
      x => x.LoadAsync(It.Is<IEnumerable<string>>(locales => locales.Contains("fr-CA") && locales.Contains("fr")), _cancellationToken),
      Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should create one message for each To recipient and attach CC/Bcc to each.")]
  public async Task Given_MultipleToRecipients_When_HandleAsync_Then_OneMessagePerTo()
  {
    Sender sender = CreateEmailSender();
    Template template = CreateTemplate();
    TemplateContent compiled = TemplateContent.PlainText("Body");
    List<Message> saved = [];

    SendMessagePayload payload = CreateValidPayload() with
    {
      Recipients =
      [
        new RecipientPayload(new EmailPayload("a@example.com")),
        new RecipientPayload(new EmailPayload("b@example.com")),
        new RecipientPayload(new EmailPayload("cc@example.com"), type: RecipientType.CC),
        new RecipientPayload(new EmailPayload("bcc@example.com"), type: RecipientType.Bcc)
      ],
      Locale = null
    };

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _templateManager.Setup(x => x.FindAsync(payload.Template, nameof(payload.Template), _cancellationToken)).ReturnsAsync(template);
    _templateRenderer.Setup(x => x.RenderAsync(
        template, It.IsAny<Locale>(), It.IsAny<User?>(), It.IsAny<ITranslator>(), It.IsAny<IReadOnlyDictionary<Identifier, VariableValue>>(), _cancellationToken))
      .ReturnsAsync(compiled);
    _messageRepository.Setup(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), _cancellationToken))
      .Callback<IEnumerable<Message>, CancellationToken>((messages, _) => saved.AddRange(messages))
      .Returns(Task.CompletedTask);

    SendMessageResult result = await _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken);

    Assert.Equal(2, saved.Count);
    Assert.All(saved, message =>
    {
      Assert.Equal(3, message.Recipients.Count);
      Assert.Equal(_defaultLanguage.Locale, message.ResolvedLocale);
      Assert.Null(message.RequestedLocale);
    });
    Assert.Equal(2, result.Ids.Count);
  }

  [Fact(DisplayName = "HandleAsync: it should resolve a user recipient then render and save.")]
  public async Task Given_UserRecipient_When_HandleAsync_Then_Saved()
  {
    Sender sender = CreateEmailSender();
    Template template = CreateTemplate();
    User user = new UserBuilder()
      .WithUniqueName("ada")
      .WithEmail(new EmailPayload("ada@example.com"))
      .Build();
    TemplateContent compiled = TemplateContent.PlainText("Hi");
    SendMessagePayload payload = CreateValidPayload() with
    {
      Recipients = [new RecipientPayload(user.EntityId)],
      Locale = null
    };

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<IEnumerable<UserId>>(), _cancellationToken)).ReturnsAsync([user]);
    _templateManager.Setup(x => x.FindAsync(payload.Template, nameof(payload.Template), _cancellationToken)).ReturnsAsync(template);
    _templateRenderer.Setup(x => x.RenderAsync(
        template, It.IsAny<Locale>(), It.IsAny<User?>(), It.IsAny<ITranslator>(), It.IsAny<IReadOnlyDictionary<Identifier, VariableValue>>(), _cancellationToken))
      .ReturnsAsync(compiled);
    _messageRepository.Setup(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), _cancellationToken)).Returns(Task.CompletedTask);

    SendMessageResult result = await _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken);

    Assert.Single(result.Ids);
    _userRepository.Verify(x => x.LoadAsync(It.IsAny<IEnumerable<UserId>>(), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when a user recipient is missing.")]
  public async Task Given_MissingUserRecipient_When_HandleAsync_Then_EntityNotFoundException()
  {
    Sender sender = CreateEmailSender();
    Guid missingUserId = Guid.NewGuid();
    SendMessagePayload payload = CreateValidPayload() with
    {
      Recipients = [new RecipientPayload(missingUserId)]
    };

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<IEnumerable<UserId>>(), _cancellationToken)).ReturnsAsync([]);

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken));

    Assert.Equal(nameof(payload.Recipients), exception.Data["PropertyName"]);
    Assert.Equal(missingUserId.ToString(), exception.Data["AttemptedValue"]);
    _templateManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    _messageRepository.Verify(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when a user recipient has no contact.")]
  public async Task Given_UserWithoutContact_When_HandleAsync_Then_ValidationException()
  {
    Sender sender = CreateEmailSender();
    User user = new UserBuilder().WithUniqueName("ada").Build();
    SendMessagePayload payload = CreateValidPayload() with
    {
      Recipients = [new RecipientPayload(user.EntityId)]
    };

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<IEnumerable<UserId>>(), _cancellationToken)).ReturnsAsync([user]);

    await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken));

    _messageRepository.Verify(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when the payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    SendMessagePayload payload = new("", "");

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(SendMessagePayload.Sender));
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(SendMessagePayload.Template));
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(SendMessagePayload.Recipients));
    _senderManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should propagate when the sender cannot be found.")]
  public async Task Given_MissingSender_When_HandleAsync_Then_Propagates()
  {
    SendMessagePayload payload = CreateValidPayload(Guid.NewGuid().ToString(), "Welcome");
    EntityNotFoundException expected = new(realmId: null, Sender.EntityType, payload.Sender, nameof(payload.Sender));

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken))
      .ThrowsAsync(expected);

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken));

    Assert.Same(expected, exception);
    _messageRepository.Verify(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should propagate when the template cannot be found.")]
  public async Task Given_MissingTemplate_When_HandleAsync_Then_Propagates()
  {
    Sender sender = CreateEmailSender();
    SendMessagePayload payload = CreateValidPayload("Email", "MissingTemplate");
    EntityNotFoundException expected = new(realmId: null, Template.EntityType, payload.Template, nameof(payload.Template));

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _templateManager.Setup(x => x.FindAsync(payload.Template, nameof(payload.Template), _cancellationToken))
      .ThrowsAsync(expected);

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken));

    Assert.Same(expected, exception);
    _messageRepository.Verify(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should store encrypted variables and pass decrypted ones to RenderAsync.")]
  public async Task Given_Variables_When_HandleAsync_Then_EncryptedVariablesPersisted()
  {
    Sender sender = CreateEmailSender();
    Template template = CreateTemplate();
    TemplateContent compiled = TemplateContent.PlainText("Body");
    List<Message> saved = [];
    SendMessagePayload payload = CreateValidPayload();

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _templateManager.Setup(x => x.FindAsync(payload.Template, nameof(payload.Template), _cancellationToken)).ReturnsAsync(template);
    _templateRenderer.Setup(x => x.RenderAsync(
        template,
        It.IsAny<Locale>(),
        It.IsAny<User?>(),
        It.IsAny<ITranslator>(),
        It.Is<IReadOnlyDictionary<Identifier, VariableValue>>(vars => vars[new Identifier("first_name")].Value == "Ada"),
        _cancellationToken))
      .ReturnsAsync(compiled);
    _messageRepository.Setup(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), _cancellationToken))
      .Callback<IEnumerable<Message>, CancellationToken>((messages, _) => saved.AddRange(messages))
      .Returns(Task.CompletedTask);

    await _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken);

    Message message = Assert.Single(saved);
    Assert.Equal("enc:Ada", message.Variables[new Identifier("first_name")].Value);
    _encryptionManager.Verify(x => x.Encrypt("Ada"), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should persist IsDryRun from the payload.")]
  public async Task Given_DryRunPayload_When_HandleAsync_Then_MessageIsDryRun()
  {
    Sender sender = CreateEmailSender();
    Template template = CreateTemplate();
    TemplateContent compiled = TemplateContent.PlainText("Body");
    List<Message> saved = [];
    SendMessagePayload payload = CreateValidPayload() with { IsDryRun = true, Locale = null };

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _templateManager.Setup(x => x.FindAsync(payload.Template, nameof(payload.Template), _cancellationToken)).ReturnsAsync(template);
    _templateRenderer.Setup(x => x.RenderAsync(
        template, It.IsAny<Locale>(), It.IsAny<User?>(), It.IsAny<ITranslator>(), It.IsAny<IReadOnlyDictionary<Identifier, VariableValue>>(), _cancellationToken))
      .ReturnsAsync(compiled);
    _messageRepository.Setup(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), _cancellationToken))
      .Callback<IEnumerable<Message>, CancellationToken>((messages, _) => saved.AddRange(messages))
      .Returns(Task.CompletedTask);

    await _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken);

    Assert.True(Assert.Single(saved).IsDryRun);
  }

  [Fact(DisplayName = "HandleAsync: it should use the user locale when IgnoreUserLocale is false.")]
  public async Task Given_UserLocale_When_HandleAsync_Then_UserLocaleResolved()
  {
    Sender sender = CreateEmailSender();
    Template template = CreateTemplate();
    User user = new UserBuilder()
      .WithUniqueName("ada")
      .WithEmail(new EmailPayload("ada@example.com"))
      .Build();
    user.Update(
      firstName: null,
      middleName: null,
      lastName: null,
      nickname: null,
      birthdate: null,
      gender: null,
      locale: new Optional<Locale>(new Locale("fr")),
      timeZone: null,
      picture: null,
      profile: null,
      website: null,
      customAttributes: null);
    TemplateContent compiled = TemplateContent.PlainText("Bonjour");
    List<Message> saved = [];
    SendMessagePayload payload = CreateValidPayload() with
    {
      Recipients = [new RecipientPayload(user.EntityId)],
      Locale = "en",
      IgnoreUserLocale = false
    };

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<IEnumerable<UserId>>(), _cancellationToken)).ReturnsAsync([user]);
    _templateManager.Setup(x => x.FindAsync(payload.Template, nameof(payload.Template), _cancellationToken)).ReturnsAsync(template);
    _templateRenderer.Setup(x => x.RenderAsync(
        template, It.IsAny<Locale>(), It.IsAny<User?>(), It.IsAny<ITranslator>(), It.IsAny<IReadOnlyDictionary<Identifier, VariableValue>>(), _cancellationToken))
      .ReturnsAsync(compiled);
    _messageRepository.Setup(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), _cancellationToken))
      .Callback<IEnumerable<Message>, CancellationToken>((messages, _) => saved.AddRange(messages))
      .Returns(Task.CompletedTask);

    await _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken);

    Message message = Assert.Single(saved);
    Assert.Equal(new Locale("fr"), message.ResolvedLocale);
    Assert.Equal(new Locale("en"), message.RequestedLocale);
    Assert.False(message.IgnoreUserLocale);
  }

  [Fact(DisplayName = "HandleAsync: it should ignore the user locale when IgnoreUserLocale is true.")]
  public async Task Given_IgnoreUserLocale_When_HandleAsync_Then_RequestedLocaleResolved()
  {
    Sender sender = CreateEmailSender();
    Template template = CreateTemplate();
    User user = new UserBuilder()
      .WithUniqueName("ada")
      .WithEmail(new EmailPayload("ada@example.com"))
      .Build();
    user.Update(
      firstName: null,
      middleName: null,
      lastName: null,
      nickname: null,
      birthdate: null,
      gender: null,
      locale: new Optional<Locale>(new Locale("fr")),
      timeZone: null,
      picture: null,
      profile: null,
      website: null,
      customAttributes: null);
    TemplateContent compiled = TemplateContent.PlainText("Hello");
    List<Message> saved = [];
    SendMessagePayload payload = CreateValidPayload() with
    {
      Recipients = [new RecipientPayload(user.EntityId)],
      Locale = "en",
      IgnoreUserLocale = true
    };

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<IEnumerable<UserId>>(), _cancellationToken)).ReturnsAsync([user]);
    _templateManager.Setup(x => x.FindAsync(payload.Template, nameof(payload.Template), _cancellationToken)).ReturnsAsync(template);
    _templateRenderer.Setup(x => x.RenderAsync(
        template, new Locale("en"), It.IsAny<User?>(), It.IsAny<ITranslator>(), It.IsAny<IReadOnlyDictionary<Identifier, VariableValue>>(), _cancellationToken))
      .ReturnsAsync(compiled);
    _messageRepository.Setup(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), _cancellationToken))
      .Callback<IEnumerable<Message>, CancellationToken>((messages, _) => saved.AddRange(messages))
      .Returns(Task.CompletedTask);

    await _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken);

    Message message = Assert.Single(saved);
    Assert.Equal(new Locale("en"), message.ResolvedLocale);
    Assert.True(message.IgnoreUserLocale);
  }

  [Fact(DisplayName = "HandleAsync: it should forward the cancellation token to collaborators.")]
  public async Task Given_CancellationToken_When_HandleAsync_Then_TokenForwarded()
  {
    Sender sender = CreateEmailSender();
    Template template = CreateTemplate();
    TemplateContent compiled = TemplateContent.PlainText("Body");
    SendMessagePayload payload = CreateValidPayload() with { Locale = null };
    using CancellationTokenSource cts = new();

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), cts.Token)).ReturnsAsync(sender);
    _templateManager.Setup(x => x.FindAsync(payload.Template, nameof(payload.Template), cts.Token)).ReturnsAsync(template);
    _languageRepository.Setup(x => x.LoadDefaultAsync(cts.Token)).ReturnsAsync(_defaultLanguage);
    _languageRepository.Setup(x => x.LoadAsync(It.IsAny<IEnumerable<string>>(), cts.Token)).ReturnsAsync([]);
    _templateRenderer.Setup(x => x.RenderAsync(
        template, It.IsAny<Locale>(), It.IsAny<User?>(), It.IsAny<ITranslator>(), It.IsAny<IReadOnlyDictionary<Identifier, VariableValue>>(), cts.Token))
      .ReturnsAsync(compiled);
    _messageRepository.Setup(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), cts.Token)).Returns(Task.CompletedTask);

    await _handler.HandleAsync(new SendMessageCommand(payload), cts.Token);

    _senderManager.Verify(x => x.FindAsync(payload.Sender, nameof(payload.Sender), cts.Token), Times.Once);
    _messageRepository.Verify(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), cts.Token), Times.Once);
    _messageRepository.Verify(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), _cancellationToken), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should use payload ScheduledOn when provided.")]
  public async Task Given_ScheduledOn_When_HandleAsync_Then_Persisted()
  {
    Sender sender = CreateEmailSender();
    Template template = CreateTemplate();
    TemplateContent compiled = TemplateContent.PlainText("Body");
    List<Message> saved = [];
    DateTime scheduledOn = new(2026, 12, 20, 15, 30, 0, DateTimeKind.Utc);
    SendMessagePayload payload = CreateValidPayload() with { ScheduledOn = scheduledOn, Locale = null };

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _templateManager.Setup(x => x.FindAsync(payload.Template, nameof(payload.Template), _cancellationToken)).ReturnsAsync(template);
    _templateRenderer.Setup(x => x.RenderAsync(
        template, It.IsAny<Locale>(), It.IsAny<User?>(), It.IsAny<ITranslator>(), It.IsAny<IReadOnlyDictionary<Identifier, VariableValue>>(), _cancellationToken))
      .ReturnsAsync(compiled);
    _messageRepository.Setup(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), _cancellationToken))
      .Callback<IEnumerable<Message>, CancellationToken>((messages, _) => saved.AddRange(messages))
      .Returns(Task.CompletedTask);

    await _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken);

    Message message = Assert.Single(saved);
    Assert.Equal(scheduledOn, message.ScheduledOn);
    Assert.Equal(_now, message.CreatedOn);
  }

  [Fact(DisplayName = "HandleAsync: it should use the default language when Locale is whitespace.")]
  public async Task Given_WhitespaceLocale_When_HandleAsync_Then_DefaultLocaleResolved()
  {
    Sender sender = CreateEmailSender();
    Template template = CreateTemplate();
    TemplateContent compiled = TemplateContent.PlainText("Body");
    List<Message> saved = [];
    SendMessagePayload payload = CreateValidPayload() with { Locale = "   " };

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _templateManager.Setup(x => x.FindAsync(payload.Template, nameof(payload.Template), _cancellationToken)).ReturnsAsync(template);
    _templateRenderer.Setup(x => x.RenderAsync(
        template, _defaultLanguage.Locale, It.IsAny<User?>(), It.IsAny<ITranslator>(), It.IsAny<IReadOnlyDictionary<Identifier, VariableValue>>(), _cancellationToken))
      .ReturnsAsync(compiled);
    _messageRepository.Setup(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), _cancellationToken))
      .Callback<IEnumerable<Message>, CancellationToken>((messages, _) => saved.AddRange(messages))
      .Returns(Task.CompletedTask);

    await _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken);

    Message message = Assert.Single(saved);
    Assert.Null(message.RequestedLocale);
    Assert.Equal(_defaultLanguage.Locale, message.ResolvedLocale);
  }

  [Fact(DisplayName = "HandleAsync: it should use the requested locale when the user has no locale.")]
  public async Task Given_UserWithoutLocale_When_HandleAsync_Then_RequestedLocaleResolved()
  {
    Sender sender = CreateEmailSender();
    Template template = CreateTemplate();
    User user = new UserBuilder()
      .WithUniqueName("ada")
      .WithEmail(new EmailPayload("ada@example.com"))
      .Build();
    TemplateContent compiled = TemplateContent.PlainText("Hello");
    List<Message> saved = [];
    SendMessagePayload payload = CreateValidPayload() with
    {
      Recipients = [new RecipientPayload(user.EntityId)],
      Locale = "en",
      IgnoreUserLocale = false
    };

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<IEnumerable<UserId>>(), _cancellationToken)).ReturnsAsync([user]);
    _templateManager.Setup(x => x.FindAsync(payload.Template, nameof(payload.Template), _cancellationToken)).ReturnsAsync(template);
    _templateRenderer.Setup(x => x.RenderAsync(
        template, new Locale("en"), It.IsAny<User?>(), It.IsAny<ITranslator>(), It.IsAny<IReadOnlyDictionary<Identifier, VariableValue>>(), _cancellationToken))
      .ReturnsAsync(compiled);
    _messageRepository.Setup(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), _cancellationToken))
      .Callback<IEnumerable<Message>, CancellationToken>((messages, _) => saved.AddRange(messages))
      .Returns(Task.CompletedTask);

    await _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken);

    Message message = Assert.Single(saved);
    Assert.Equal(new Locale("en"), message.ResolvedLocale);
    Assert.Null(user.Locale);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when a CC user recipient is missing.")]
  public async Task Given_MissingCcUser_When_HandleAsync_Then_EntityNotFoundException()
  {
    Sender sender = CreateEmailSender();
    Guid missingUserId = Guid.NewGuid();
    SendMessagePayload payload = CreateValidPayload() with
    {
      Recipients =
      [
        new RecipientPayload(new EmailPayload("ada@example.com")),
        new RecipientPayload(missingUserId, type: RecipientType.CC)
      ]
    };

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _userRepository.Setup(x => x.LoadAsync(It.IsAny<IEnumerable<UserId>>(), _cancellationToken)).ReturnsAsync([]);

    EntityNotFoundException exception = await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken));

    Assert.Equal(nameof(payload.Recipients), exception.Data["PropertyName"]);
    Assert.Equal(missingUserId.ToString(), exception.Data["AttemptedValue"]);
    _messageRepository.Verify(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should not save when template rendering fails.")]
  public async Task Given_RenderFailure_When_HandleAsync_Then_NotSaved()
  {
    Sender sender = CreateEmailSender();
    Template template = CreateTemplate();
    InvalidOperationException expected = new("render failed");
    SendMessagePayload payload = CreateValidPayload() with { Locale = null };

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _templateManager.Setup(x => x.FindAsync(payload.Template, nameof(payload.Template), _cancellationToken)).ReturnsAsync(template);
    _templateRenderer.Setup(x => x.RenderAsync(
        template, It.IsAny<Locale>(), It.IsAny<User?>(), It.IsAny<ITranslator>(), It.IsAny<IReadOnlyDictionary<Identifier, VariableValue>>(), _cancellationToken))
      .ThrowsAsync(expected);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken));

    Assert.Same(expected, exception);
    _messageRepository.Verify(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should assign the application realm to created messages.")]
  public async Task Given_RealmContext_When_HandleAsync_Then_MessageHasRealm()
  {
    RealmId realmId = RealmId.NewId();
    _applicationContext.SetupGet(x => x.RealmId).Returns(realmId);

    Sender sender = new(SenderId.NewId(realmId), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));
    Template template = new(TemplateId.NewId(realmId), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    TemplateContent compiled = TemplateContent.PlainText("Body");
    List<Message> saved = [];
    SendMessagePayload payload = CreateValidPayload() with { Locale = null };

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _templateManager.Setup(x => x.FindAsync(payload.Template, nameof(payload.Template), _cancellationToken)).ReturnsAsync(template);
    _templateRenderer.Setup(x => x.RenderAsync(
        template, It.IsAny<Locale>(), It.IsAny<User?>(), It.IsAny<ITranslator>(), It.IsAny<IReadOnlyDictionary<Identifier, VariableValue>>(), _cancellationToken))
      .ReturnsAsync(compiled);
    _messageRepository.Setup(x => x.SaveAsync(It.IsAny<IEnumerable<Message>>(), _cancellationToken))
      .Callback<IEnumerable<Message>, CancellationToken>((messages, _) => saved.AddRange(messages))
      .Returns(Task.CompletedTask);

    await _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken);

    Message message = Assert.Single(saved);
    Assert.Equal(realmId, message.RealmId);
  }

  private static SendMessagePayload CreateValidPayload(string sender = "Email", string template = "Welcome")
    => new(sender, template)
    {
      Recipients = [new RecipientPayload(new EmailPayload("ada@example.com"))],
      Variables = { ["first_name"] = "Ada" },
      Locale = "en",
      IsDemo = true
    };

  private static Sender CreateEmailSender()
    => new(SenderId.NewId(realmId: null), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));

  private Template CreateTemplate(string? subject = null)
  {
    Template template = new(TemplateId.NewId(realmId: null), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    if (subject is not null)
    {
      template.Update(displayName: null, description: null, new Contracts.Optional<TemplateSubject>(new TemplateSubject(subject)), content: null);
    }
    return template;
  }
}
