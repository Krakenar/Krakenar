using Krakenar.Contracts.Senders;
using Krakenar.Core.Actors;
using Krakenar.Core.Contacts;
using Krakenar.Core.Permissions;
using Krakenar.Core.Senders.Settings;
using Moq;

namespace Krakenar.Core.Senders.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class SetDefaultSenderCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly DateTime _now = new(2026, 12, 11, 21, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<ISenderQuerier> _senderQuerier = new();
  private readonly Mock<ISenderRepository> _senderRepository = new();

  private readonly SetDefaultSenderCommandHandler _handler;

  public SetDefaultSenderCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new SetDefaultSenderCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _senderQuerier.Object,
      _senderRepository.Object);

    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _permissionService.Setup(x => x.CheckAsync(Actions.SetDefault, It.IsAny<Sender>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should unset the current default sender of the same kind and set the new default.")]
  public async Task Given_NonDefaultSenderWithExistingDefault_When_HandleAsync_Then_DefaultSwitched()
  {
    Guid id = Guid.NewGuid();
    SenderId senderId = new(realmId: null, id);
    Sender currentDefault = new(SenderId.NewId(null), new Email("old-default@example.com"), new SendGridSettings("key1"), isDefault: true);
    Sender target = new(senderId, new Email("new-default@example.com"), new SendGridSettings("key2"), isDefault: false);
    SenderDto dto = new() { Id = id, Kind = SenderKind.Email, IsDefault = true };

    _senderRepository.Setup(x => x.LoadAsync(senderId, _cancellationToken)).ReturnsAsync(target);
    _senderRepository.Setup(x => x.LoadDefaultAsync(SenderKind.Email, _cancellationToken)).ReturnsAsync(currentDefault);
    _senderQuerier.Setup(x => x.ReadAsync(target, _cancellationToken)).ReturnsAsync(dto);

    SenderDto result = await _handler.HandleAsync(new SetDefaultSenderCommand(id), _cancellationToken);

    Assert.Same(dto, result);
    Assert.False(currentDefault.IsDefault);
    Assert.True(target.IsDefault);
    _permissionService.Verify(x => x.CheckAsync(Actions.SetDefault, target, _cancellationToken), Times.Once);
    _senderRepository.Verify(
      x => x.SaveAsync(It.Is<IEnumerable<Sender>>(s => s.SequenceEqual(new[] { currentDefault, target })), _cancellationToken),
      Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should set the sender as default when no default sender of the same kind exists.")]
  public async Task Given_NonDefaultSenderWithoutExistingDefault_When_HandleAsync_Then_SetAsDefault()
  {
    Guid id = Guid.NewGuid();
    SenderId senderId = new(realmId: null, id);
    Sender target = new(senderId, new Phone("+15148454636", "CA"), new TwilioSettings("AC123", "token"), isDefault: false);
    SenderDto dto = new() { Id = id, Kind = SenderKind.Phone, IsDefault = true };

    _senderRepository.Setup(x => x.LoadAsync(senderId, _cancellationToken)).ReturnsAsync(target);
    _senderRepository.Setup(x => x.LoadDefaultAsync(SenderKind.Phone, _cancellationToken)).ReturnsAsync((Sender?)null);
    _senderQuerier.Setup(x => x.ReadAsync(target, _cancellationToken)).ReturnsAsync(dto);

    SenderDto result = await _handler.HandleAsync(new SetDefaultSenderCommand(id), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(target.IsDefault);
    _senderRepository.Verify(
      x => x.SaveAsync(It.Is<IEnumerable<Sender>>(s => s.SequenceEqual(new[] { target })), _cancellationToken),
      Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should do nothing when the sender is already the default.")]
  public async Task Given_AlreadyDefaultSender_When_HandleAsync_Then_NoChangesSaved()
  {
    Guid id = Guid.NewGuid();
    SenderId senderId = new(realmId: null, id);
    Sender target = new(senderId, new Email("default@example.com"), new SendGridSettings("key"), isDefault: true);
    SenderDto dto = new() { Id = id, Kind = SenderKind.Email, IsDefault = true };

    _senderRepository.Setup(x => x.LoadAsync(senderId, _cancellationToken)).ReturnsAsync(target);
    _senderQuerier.Setup(x => x.ReadAsync(target, _cancellationToken)).ReturnsAsync(dto);

    SenderDto result = await _handler.HandleAsync(new SetDefaultSenderCommand(id), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(target.IsDefault);
    _senderRepository.Verify(x => x.LoadDefaultAsync(It.IsAny<SenderKind>(), It.IsAny<CancellationToken>()), Times.Never);
    _senderRepository.Verify(x => x.SaveAsync(It.IsAny<IEnumerable<Sender>>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when sender is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    _senderRepository.Setup(x => x.LoadAsync(It.IsAny<SenderId>(), _cancellationToken)).ReturnsAsync((Sender?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new SetDefaultSenderCommand(Guid.NewGuid()), _cancellationToken));

    _senderRepository.Verify(x => x.SaveAsync(It.IsAny<IEnumerable<Sender>>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
