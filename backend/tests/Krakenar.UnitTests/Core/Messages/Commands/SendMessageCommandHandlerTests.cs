using FluentValidation;
using Krakenar.Contracts.Contacts;
using Krakenar.Contracts.Messages;
using Krakenar.Core.Contacts;
using Krakenar.Core.Senders;
using Krakenar.Core.Senders.Settings;
using Krakenar.Core.Settings;
using Krakenar.Core.Templates;
using Moq;

namespace Krakenar.Core.Messages.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class SendMessageCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken = default;
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<ISenderManager> _senderManager = new();
  private readonly Mock<ITemplateManager> _templateManager = new();

  private readonly SendMessageCommandHandler _handler;

  public SendMessageCommandHandlerTests()
  {
    _handler = new SendMessageCommandHandler(
      _applicationContext.Object,
      _senderManager.Object,
      _templateManager.Object);
  }

  [Fact(DisplayName = "HandleAsync: it should resolve sender and template then throw NotImplementedException.")]
  public async Task Given_ValidPayload_When_HandleAsync_Then_NotImplementedException()
  {
    Sender sender = CreateEmailSender();
    Template template = CreateTemplate();
    SendMessagePayload payload = CreateValidPayload(sender.EntityId.ToString(), template.UniqueName.Value);

    _senderManager.Setup(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken)).ReturnsAsync(sender);
    _templateManager.Setup(x => x.FindAsync(payload.Template, nameof(payload.Template), _cancellationToken)).ReturnsAsync(template);

    await Assert.ThrowsAsync<NotImplementedException>(
      () => _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken));

    _senderManager.Verify(x => x.FindAsync(payload.Sender, nameof(payload.Sender), _cancellationToken), Times.Once);
    _templateManager.Verify(x => x.FindAsync(payload.Template, nameof(payload.Template), _cancellationToken), Times.Once);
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
    _templateManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when a recipient type is invalid.")]
  public async Task Given_InvalidRecipientType_When_HandleAsync_Then_ValidationException()
  {
    SendMessagePayload payload = CreateValidPayload() with
    {
      Recipients = [new RecipientPayload(new EmailPayload("ada@example.com")) { Type = (RecipientType)999 }]
    };

    await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new SendMessageCommand(payload), _cancellationToken));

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
    _templateManager.Verify(x => x.FindAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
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
  }

  private static SendMessagePayload CreateValidPayload(string sender = "Email", string template = "Welcome")
    => new(sender, template)
    {
      Recipients = [new RecipientPayload(new EmailPayload("ada@example.com"))],
      Variables = [new VariableDto("first_name", "Ada")],
      Locale = "en",
      IsDemo = true
    };

  private Sender CreateEmailSender()
    => new(SenderId.NewId(realmId: null), new Email("no-reply@example.com"), new SendGridSettings("sg-key"));

  private Template CreateTemplate()
    => new(TemplateId.NewId(realmId: null), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
}
