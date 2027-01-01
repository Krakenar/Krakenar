using Krakenar.Contracts.Senders;
using Krakenar.Core.Actors;
using Krakenar.Core.Contacts;
using Krakenar.Core.Permissions;
using Krakenar.Core.Senders.Settings;
using Moq;

namespace Krakenar.Core.Senders.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class DeleteSenderCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly DateTime _now = new(2026, 12, 11, 20, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<ISenderQuerier> _senderQuerier = new();
  private readonly Mock<ISenderRepository> _senderRepository = new();

  private readonly DeleteSenderCommandHandler _handler;

  public DeleteSenderCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new DeleteSenderCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _senderQuerier.Object,
      _senderRepository.Object);

    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _permissionService.Setup(x => x.CheckAsync(Actions.Delete, It.IsAny<Sender>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should delete a non-default sender and return the DTO.")]
  public async Task Given_NonDefaultSender_When_HandleAsync_Then_Deleted()
  {
    Guid id = Guid.NewGuid();
    SenderId senderId = new(realmId: null, id);
    Sender sender = new(senderId, new Email("no-reply@example.com"), new SendGridSettings("api-key"), isDefault: false);
    SenderDto dto = new() { Id = id, Kind = SenderKind.Email };

    _senderRepository.Setup(x => x.LoadAsync(senderId, _cancellationToken)).ReturnsAsync(sender);
    _senderQuerier.Setup(x => x.ReadAsync(sender, _cancellationToken)).ReturnsAsync(dto);

    SenderDto result = await _handler.HandleAsync(new DeleteSenderCommand(id), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(sender.IsDeleted);
    _permissionService.Verify(x => x.CheckAsync(Actions.Delete, sender, _cancellationToken), Times.Once);
    _senderRepository.Verify(x => x.SaveAsync(sender, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should delete the default sender when it is the only sender of its kind.")]
  public async Task Given_SoleDefaultSender_When_HandleAsync_Then_Deleted()
  {
    Guid id = Guid.NewGuid();
    SenderId senderId = new(realmId: null, id);
    Sender sender = new(senderId, new Email("no-reply@example.com"), new SendGridSettings("api-key"), isDefault: true);
    SenderDto dto = new() { Id = id, Kind = SenderKind.Email, IsDefault = true };

    _senderRepository.Setup(x => x.LoadAsync(senderId, _cancellationToken)).ReturnsAsync(sender);
    _senderQuerier.Setup(x => x.CountAsync(SenderKind.Email, _cancellationToken)).ReturnsAsync(1);
    _senderQuerier.Setup(x => x.ReadAsync(sender, _cancellationToken)).ReturnsAsync(dto);

    SenderDto result = await _handler.HandleAsync(new DeleteSenderCommand(id), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(sender.IsDeleted);
    _senderRepository.Verify(x => x.SaveAsync(sender, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw CannotDeleteDefaultSenderException when other senders of the same kind exist.")]
  public async Task Given_DefaultSenderWithOthers_When_HandleAsync_Then_CannotDeleteDefaultSenderException()
  {
    Guid id = Guid.NewGuid();
    SenderId senderId = new(realmId: null, id);
    Sender sender = new(senderId, new Email("no-reply@example.com"), new SendGridSettings("api-key"), isDefault: true);

    _senderRepository.Setup(x => x.LoadAsync(senderId, _cancellationToken)).ReturnsAsync(sender);
    _senderQuerier.Setup(x => x.CountAsync(SenderKind.Email, _cancellationToken)).ReturnsAsync(2);

    CannotDeleteDefaultSenderException exception = await Assert.ThrowsAsync<CannotDeleteDefaultSenderException>(
      () => _handler.HandleAsync(new DeleteSenderCommand(id), _cancellationToken));

    Assert.Equal(id, exception.Data["SenderId"]);
    Assert.Equal(SenderKind.Email, exception.Data["SenderKind"]);
    Assert.False(sender.IsDeleted);
    _senderRepository.Verify(x => x.SaveAsync(It.IsAny<Sender>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when sender is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    _senderRepository.Setup(x => x.LoadAsync(It.IsAny<SenderId>(), _cancellationToken)).ReturnsAsync((Sender?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new DeleteSenderCommand(Guid.NewGuid()), _cancellationToken));

    _senderRepository.Verify(x => x.SaveAsync(It.IsAny<Sender>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
