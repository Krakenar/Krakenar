using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Templates;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Core.Templates.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class UpdateTemplateCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly DateTime _now = new(2026, 12, 10, 23, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<ITemplateManager> _templateManager = new();
  private readonly Mock<ITemplateQuerier> _templateQuerier = new();
  private readonly Mock<ITemplateRepository> _templateRepository = new();

  private readonly UpdateTemplateCommandHandler _handler;

  public UpdateTemplateCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new UpdateTemplateCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _templateManager.Object,
      _templateQuerier.Object,
      _templateRepository.Object);

    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(_uniqueNameSettings);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, It.IsAny<Template>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should update the template and return the DTO.")]
  public async Task Given_ValidPayload_When_HandleAsync_Then_Updated()
  {
    Guid id = Guid.NewGuid();
    TemplateId templateId = new(realmId: null, id);
    Template template = new(templateId, new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    UpdateTemplatePayload payload = new()
    {
      UniqueName = "WelcomeV2",
      DisplayName = new Optional<string>("Welcome v2"),
      Subject = new Optional<string>("Hello!"),
      Content = new TemplateContentDto(MediaTypeNames.Text.Html, "<p>Hi</p>")
    };
    TemplateDto dto = new() { Id = id, UniqueName = "WelcomeV2" };

    _templateRepository.Setup(x => x.LoadAsync(templateId, _cancellationToken)).ReturnsAsync(template);
    _templateQuerier.Setup(x => x.ReadAsync(template, _cancellationToken)).ReturnsAsync(dto);

    TemplateDto result = await _handler.HandleAsync(new UpdateTemplateCommand(id, payload), _cancellationToken);

    Assert.Same(dto, result);
    Assert.Equal("WelcomeV2", template.UniqueName.Value);
    Assert.Equal("Welcome v2", template.DisplayName?.Value);
    Assert.Equal("Hello!", template.Subject?.Value);
    Assert.Equal(MediaTypeNames.Text.Html, template.Content.Type);
    _templateManager.Verify(x => x.SaveAsync(template, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when template is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    _templateRepository.Setup(x => x.LoadAsync(It.IsAny<TemplateId>(), _cancellationToken)).ReturnsAsync((Template?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new UpdateTemplateCommand(Guid.NewGuid(), new UpdateTemplatePayload()), _cancellationToken));
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    UpdateTemplatePayload payload = new() { Content = new TemplateContentDto("application/json", "{}") };

    await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new UpdateTemplateCommand(Guid.NewGuid(), payload), _cancellationToken));
  }
}
