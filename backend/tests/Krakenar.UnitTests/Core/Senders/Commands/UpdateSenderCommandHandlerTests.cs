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
  private readonly CancellationToken _cancellationToken;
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
    _cancellationToken = default;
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

  [Fact(DisplayName = "HandleAsync: it should update a phone sender with Twilio settings.")]
  public async Task Given_ValidPhonePayload_When_HandleAsync_Then_Updated()
  {
    Guid id = Guid.NewGuid();
    SenderId senderId = new(realmId: null, id);
    Sender sender = new(senderId, new Phone("+15145550100", "CA"), new TwilioSettings("AC-old", "old-token"));

    TwilioSettingsDto twilioDto = new("AC-new", "plain-token");
    TwilioSettings newSettings = new("AC-new", "enc-token");
    UpdateSenderPayload payload = new()
    {
      Phone = new PhonePayload("+15148454636", "CA"),
      Twilio = twilioDto
    };
    SenderDto dto = new() { Id = id, Kind = SenderKind.Phone, Provider = SenderProvider.Twilio };

    _senderRepository.Setup(x => x.LoadAsync(senderId, _cancellationToken)).ReturnsAsync(sender);
    _senderManager.Setup(x => x.CreateTwilioSettings(twilioDto)).Returns(newSettings);
    _senderQuerier.Setup(x => x.ReadAsync(sender, _cancellationToken)).ReturnsAsync(dto);

    SenderDto result = await _handler.HandleAsync(new UpdateSenderCommand(id, payload), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal("+15148454636", sender.Phone.Number);
    Assert.Equal(newSettings, sender.Settings);
    _senderRepository.Verify(x => x.SaveAsync(sender, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should succeed for an empty payload without changing settings.")]
  public async Task Given_EmptyPayload_When_HandleAsync_Then_SavedUnchangedSettings()
  {
    Guid id = Guid.NewGuid();
    SenderId senderId = new(realmId: null, id);
    SendGridSettings settings = new("sg-key");
    Sender sender = new(senderId, new Email("no-reply@example.com"), settings);
    SenderDto dto = new() { Id = id };

    _senderRepository.Setup(x => x.LoadAsync(senderId, _cancellationToken)).ReturnsAsync(sender);
    _senderQuerier.Setup(x => x.ReadAsync(sender, _cancellationToken)).ReturnsAsync(dto);

    SenderDto result = await _handler.HandleAsync(new UpdateSenderCommand(id, new UpdateSenderPayload()), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal(settings, sender.Settings);
    Assert.Equal("no-reply@example.com", sender.Email.Address);
    _senderManager.Verify(x => x.CreateSendGridSettings(It.IsAny<ISendGridSettings>()), Times.Never);
    _senderRepository.Verify(x => x.SaveAsync(sender, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should clear DisplayName when Optional value is whitespace.")]
  public async Task Given_WhitespaceDisplayName_When_HandleAsync_Then_DisplayNameCleared()
  {
    Guid id = Guid.NewGuid();
    SenderId senderId = new(realmId: null, id);
    Sender sender = new(senderId, new Email("no-reply@example.com"), new SendGridSettings("sg-key"));
    sender.Update(new Optional<DisplayName>(new DisplayName("Support")), description: null, _now, _party);
    sender.ClearChanges();

    UpdateSenderPayload payload = new() { DisplayName = new Optional<string>("   ") };
    SenderDto dto = new() { Id = id };

    _senderRepository.Setup(x => x.LoadAsync(senderId, _cancellationToken)).ReturnsAsync(sender);
    _senderQuerier.Setup(x => x.ReadAsync(sender, _cancellationToken)).ReturnsAsync(dto);

    await _handler.HandleAsync(new UpdateSenderCommand(id, payload), _cancellationToken);

    Assert.Null(sender.DisplayName);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when sender is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    _senderRepository.Setup(x => x.LoadAsync(It.IsAny<SenderId>(), _cancellationToken)).ReturnsAsync((Sender?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new UpdateSenderCommand(Guid.NewGuid(), new UpdateSenderPayload()), _cancellationToken));
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when payload fields are invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    UpdateSenderPayload payload = new() { Email = new EmailPayload("not-an-email") };

    await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new UpdateSenderCommand(Guid.NewGuid(), payload), _cancellationToken));

    _senderRepository.Verify(x => x.LoadAsync(It.IsAny<SenderId>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when payload kind or provider mismatches the sender.")]
  public async Task Given_MismatchedKindOrProvider_When_HandleAsync_Then_ValidationException()
  {
    Guid id = Guid.NewGuid();
    SenderId senderId = new(realmId: null, id);
    Sender sender = new(senderId, new Email("no-reply@example.com"), new SendGridSettings("sg-key"));
    UpdateSenderPayload payload = new()
    {
      Phone = new PhonePayload("+15148454636", "CA"),
      Mailgun = new MailgunSettingsDto("mg-key", "mg.example.com")
    };

    _senderRepository.Setup(x => x.LoadAsync(senderId, _cancellationToken)).ReturnsAsync(sender);

    ValidationException exception = await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new UpdateSenderCommand(id, payload), _cancellationToken));

    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(UpdateSenderPayload.Phone) && e.ErrorCode == "NullValidator");
    Assert.Contains(exception.Errors, e => e.PropertyName == nameof(UpdateSenderPayload.Mailgun) && e.ErrorCode == "NullValidator");
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, It.IsAny<Sender>(), It.IsAny<CancellationToken>()), Times.Never);
    _senderRepository.Verify(x => x.SaveAsync(It.IsAny<Sender>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
