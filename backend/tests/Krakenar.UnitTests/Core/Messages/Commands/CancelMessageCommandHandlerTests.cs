using Krakenar.Contracts.Messages;
using Krakenar.Core.Actors;
using Krakenar.Core.Contacts;
using Krakenar.Core.Localization;
using Krakenar.Core.Permissions;
using Krakenar.Core.Realms;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;
using Moq;

namespace Krakenar.Core.Messages.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CancelMessageCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly DateTime _now = new(2026, 12, 13, 2, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);
  private readonly UniqueNameSettings _uniqueNameSettings = new();
  private readonly Locale _locale = new("en");

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IMessageQuerier> _messageQuerier = new();
  private readonly Mock<IMessageRepository> _messageRepository = new();
  private readonly Mock<IPermissionService> _permissionService = new();

  private readonly CancelMessageCommandHandler _handler;

  public CancelMessageCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new CancelMessageCommandHandler(
      _applicationContext.Object,
      _messageQuerier.Object,
      _messageRepository.Object,
      _permissionService.Object);

    _applicationContext.SetupGet(x => x.RealmId).Returns((RealmId?)null);
    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _permissionService.Setup(x => x.CheckAsync(Actions.Cancel, It.IsAny<Message>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should cancel a pending message and return the DTO.")]
  public async Task Given_PendingMessage_When_HandleAsync_Then_Cancelled()
  {
    Guid id = Guid.NewGuid();
    MessageId messageId = new(realmId: null, id);
    Message message = CreatePendingMessage(messageId);
    MessageDto dto = new() { Id = id, Status = MessageStatus.Cancelled };

    _messageRepository.Setup(x => x.LoadAsync(messageId, _cancellationToken)).ReturnsAsync(message);
    _messageQuerier.Setup(x => x.ReadAsync(message, _cancellationToken)).ReturnsAsync(dto);

    MessageDto result = await _handler.HandleAsync(new CancelMessageCommand(id), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal(MessageStatus.Cancelled, message.Status);
    Assert.Equal(_now, message.UpdatedOn);
    _permissionService.Verify(x => x.CheckAsync(Actions.Cancel, message, _cancellationToken), Times.Once);
    _messageRepository.Verify(x => x.SaveAsync(message, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when the message is missing.")]
  public async Task Given_MissingMessage_When_HandleAsync_Then_EntityNotFoundException()
  {
    _messageRepository.Setup(x => x.LoadAsync(It.IsAny<MessageId>(), _cancellationToken)).ReturnsAsync((Message?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new CancelMessageCommand(Guid.NewGuid()), _cancellationToken));

    _messageRepository.Verify(x => x.SaveAsync(It.IsAny<Message>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw MessageCannotBeCancelledException when the message is not pending.")]
  public async Task Given_SucceededMessage_When_HandleAsync_Then_MessageCannotBeCancelledException()
  {
    Guid id = Guid.NewGuid();
    MessageId messageId = new(realmId: null, id);
    Message message = CreatePendingMessage(messageId);
    message.Process();
    message.Succeed();

    _messageRepository.Setup(x => x.LoadAsync(messageId, _cancellationToken)).ReturnsAsync(message);

    MessageCannotBeCancelledException exception = await Assert.ThrowsAsync<MessageCannotBeCancelledException>(
      () => _handler.HandleAsync(new CancelMessageCommand(id), _cancellationToken));

    Assert.Equal(MessageStatus.Succeeded, exception.Data["Status"]);
    Assert.Equal(id, exception.Data["MessageId"]);
    _messageRepository.Verify(x => x.SaveAsync(It.IsAny<Message>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw MessageCannotBeCancelledException when the message is processing.")]
  public async Task Given_ProcessingMessage_When_HandleAsync_Then_MessageCannotBeCancelledException()
  {
    Guid id = Guid.NewGuid();
    MessageId messageId = new(realmId: null, id);
    Message message = CreatePendingMessage(messageId);
    message.Process();

    _messageRepository.Setup(x => x.LoadAsync(messageId, _cancellationToken)).ReturnsAsync(message);

    MessageCannotBeCancelledException exception = await Assert.ThrowsAsync<MessageCannotBeCancelledException>(
      () => _handler.HandleAsync(new CancelMessageCommand(id), _cancellationToken));

    Assert.Equal(MessageStatus.Processing, exception.Data["Status"]);
    Assert.Equal(id, exception.Data["MessageId"]);
    _messageRepository.Verify(x => x.SaveAsync(It.IsAny<Message>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  private Message CreatePendingMessage(MessageId id)
  {
    Sender sender = new(SenderId.NewId(id.RealmId), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));
    Template template = new(TemplateId.NewId(id.RealmId), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    Recipient recipient = new(RecipientType.To, new Email("ada@example.com"));
    return new(id, sender, [recipient], template, _locale, TemplateContent.PlainText("Body"));
  }
}
