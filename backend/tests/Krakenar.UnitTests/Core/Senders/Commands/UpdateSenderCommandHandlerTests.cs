using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Senders;
using Krakenar.Contracts.Senders.Settings;
using Krakenar.Core.Actors;
using Krakenar.Core.Contacts;
using Krakenar.Core.Permissions;
using Krakenar.Core.Senders.Settings;
using Moq;

namespace Krakenar.Core.Senders.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateSenderCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly DateTime _now = new(2026, 12, 11, 20, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<ISenderManager> _senderManager = new();
  private readonly Mock<ISenderQuerier> _senderQuerier = new();
  private readonly Mock<ISenderRepository> _senderRepository = new();

  private readonly UpdateSenderCommandHandler _handler;

  public UpdateSenderCommandHandlerTests()
  {
    _handler = new UpdateSenderCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _senderManager.Object,
      _senderQuerier.Object,
      _senderRepository.Object);

    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, It.IsAny<Sender>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should update the sender and return the DTO.")]
  public async Task Given_ValidPayload_When_HandleAsync_Then_Updated()
  {
    Guid id = Guid.NewGuid();
    SenderId senderId = new(realmId: null, id);
    Sender sender = new(senderId, new Email("old@example.com"), new SendGridSettings("old-key"));

    SendGridSettingsDto sendGridDto = new("new-plain-key");
    SendGridSettings newSettings = new("new-enc-key");
    UpdateSenderPayload payload = new()
    {
      Email = new EmailPayload("new@example.com"),
      DisplayName = new Optional<string>("Support"),
      Description = new Optional<string>("Primary support email."),
      SendGrid = sendGridDto
    };
    SenderDto dto = new() { Id = id, Kind = SenderKind.Email, Provider = SenderProvider.SendGrid };

    _senderRepository.Setup(x => x.LoadAsync(senderId, _cancellationToken)).ReturnsAsync(sender);
    _senderManager.Setup(x => x.CreateSendGridSettings(sendGridDto)).Returns(newSettings);
    _senderQuerier.Setup(x => x.ReadAsync(sender, _cancellationToken)).ReturnsAsync(dto);

    SenderDto result = await _handler.HandleAsync(new UpdateSenderCommand(id, payload), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal("new@example.com", sender.Email.Address);
    Assert.Equal("Support", sender.DisplayName?.Value);
    Assert.Equal("Primary support email.", sender.Description?.Value);
    Assert.Equal(newSettings, sender.Settings);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, sender, _cancellationToken), Times.Once);
    _senderRepository.Verify(x => x.SaveAsync(sender, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when sender is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    _senderRepository.Setup(x => x.LoadAsync(It.IsAny<SenderId>(), _cancellationToken)).ReturnsAsync((Sender?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new UpdateSenderCommand(Guid.NewGuid(), new UpdateSenderPayload()), _cancellationToken));
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    UpdateSenderPayload payload = new() { Email = new EmailPayload("not-an-email") };

    await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new UpdateSenderCommand(Guid.NewGuid(), payload), _cancellationToken));
  }
}
