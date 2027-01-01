using FluentValidation;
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
public class CreateOrReplaceSenderCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly DateTime _now = new(2026, 12, 11, 20, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<ISenderManager> _senderManager = new();
  private readonly Mock<ISenderQuerier> _senderQuerier = new();
  private readonly Mock<ISenderRepository> _senderRepository = new();

  private readonly CreateOrReplaceSenderCommandHandler _handler;

  public CreateOrReplaceSenderCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new CreateOrReplaceSenderCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _senderManager.Object,
      _senderQuerier.Object,
      _senderRepository.Object);

    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _permissionService.Setup(x => x.CheckAsync(Actions.CreateSender, _cancellationToken)).Returns(Task.CompletedTask);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, It.IsAny<Sender>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should create a default email sender when no default email sender exists.")]
  public async Task Given_NewEmailSenderAndNoDefault_When_HandleAsync_Then_CreatedAsDefault()
  {
    SendGridSettingsDto sendGridDto = new("plain-key");
    SendGridSettings encryptedSettings = new("enc-key");
    CreateOrReplaceSenderPayload payload = new()
    {
      Email = new EmailPayload("no-reply@example.com"),
      SendGrid = sendGridDto
    };
    SenderDto dto = new() { Kind = SenderKind.Email, Provider = SenderProvider.SendGrid, IsDefault = true };

    _senderManager.Setup(x => x.CreateSendGridSettings(sendGridDto)).Returns(encryptedSettings);
    _senderQuerier.Setup(x => x.DefaultExistsAsync(SenderKind.Email, _cancellationToken)).ReturnsAsync(false);
    _senderQuerier.Setup(x => x.ReadAsync(It.IsAny<Sender>(), _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceSenderResult result = await _handler.HandleAsync(new CreateOrReplaceSenderCommand(payload, Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.Same(dto, result.Sender);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateSender, _cancellationToken), Times.Once);
    _senderRepository.Verify(
      x => x.SaveAsync(It.Is<Sender>(s => s.Kind == SenderKind.Email && s.IsDefault && s.Email.Address == "no-reply@example.com"), _cancellationToken),
      Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should create a non-default phone sender when a default phone sender already exists.")]
  public async Task Given_NewPhoneSenderAndDefaultExists_When_HandleAsync_Then_CreatedAsNonDefault()
  {
    TwilioSettingsDto twilioDto = new("AC123", "plain-token");
    TwilioSettings encryptedSettings = new("AC123", "enc-token");
    CreateOrReplaceSenderPayload payload = new()
    {
      Phone = new PhonePayload("+15148454636", "CA"),
      Twilio = twilioDto
    };
    SenderDto dto = new() { Kind = SenderKind.Phone, Provider = SenderProvider.Twilio, IsDefault = false };

    _senderManager.Setup(x => x.CreateTwilioSettings(twilioDto)).Returns(encryptedSettings);
    _senderQuerier.Setup(x => x.DefaultExistsAsync(SenderKind.Phone, _cancellationToken)).ReturnsAsync(true);
    _senderQuerier.Setup(x => x.ReadAsync(It.IsAny<Sender>(), _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceSenderResult result = await _handler.HandleAsync(new CreateOrReplaceSenderCommand(payload, Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.Same(dto, result.Sender);
    _senderRepository.Verify(
      x => x.SaveAsync(It.Is<Sender>(s => s.Kind == SenderKind.Phone && !s.IsDefault && s.Provider == SenderProvider.Twilio), _cancellationToken),
      Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should replace an existing sender when found.")]
  public async Task Given_ExistingSender_When_HandleAsync_Then_Replaced()
  {
    Guid id = Guid.NewGuid();
    SenderId senderId = new(realmId: null, id);
    Sender existing = new(senderId, new Email("old@example.com"), new SendGridSettings("old-key"));

    SendGridSettingsDto sendGridDto = new("new-plain-key");
    SendGridSettings newSettings = new("new-enc-key");
    CreateOrReplaceSenderPayload payload = new()
    {
      Email = new EmailPayload("new@example.com"),
      SendGrid = sendGridDto
    };
    SenderDto dto = new() { Id = id, Kind = SenderKind.Email, Provider = SenderProvider.SendGrid };

    _senderRepository.Setup(x => x.LoadAsync(senderId, _cancellationToken)).ReturnsAsync(existing);
    _senderManager.Setup(x => x.CreateSendGridSettings(sendGridDto)).Returns(newSettings);
    _senderQuerier.Setup(x => x.ReadAsync(existing, _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceSenderResult result = await _handler.HandleAsync(new CreateOrReplaceSenderCommand(payload, id), _cancellationToken);

    Assert.False(result.Created);
    Assert.Same(dto, result.Sender);
    Assert.Equal("new@example.com", existing.Email.Address);
    Assert.Equal(newSettings, existing.Settings);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, existing, _cancellationToken), Times.Once);
    _senderRepository.Verify(x => x.SaveAsync(existing, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceSenderPayload payload = new();

    await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceSenderCommand(payload, Id: null), _cancellationToken));
  }
}
