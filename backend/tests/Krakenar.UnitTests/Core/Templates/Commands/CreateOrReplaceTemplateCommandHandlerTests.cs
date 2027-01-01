using FluentValidation;
using Krakenar.Contracts.Templates;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Core.Templates.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class CreateOrReplaceTemplateCommandHandlerTests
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

  private readonly CreateOrReplaceTemplateCommandHandler _handler;

  public CreateOrReplaceTemplateCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new CreateOrReplaceTemplateCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _templateManager.Object,
      _templateQuerier.Object,
      _templateRepository.Object);

    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _applicationContext.SetupGet(x => x.UniqueNameSettings).Returns(_uniqueNameSettings);
    _permissionService.Setup(x => x.CheckAsync(Actions.CreateTemplate, _cancellationToken)).Returns(Task.CompletedTask);
    _permissionService.Setup(x => x.CheckAsync(Actions.Update, It.IsAny<Template>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should create a new template when not found.")]
  public async Task Given_NewTemplate_When_HandleAsync_Then_Created()
  {
    CreateOrReplaceTemplatePayload payload = new()
    {
      UniqueName = "Welcome",
      DisplayName = "Welcome Email",
      Description = "Sent on signup.",
      Subject = "Welcome!",
      Content = new TemplateContentDto(MediaTypeNames.Text.Html, "<p>Hi</p>")
    };
    TemplateDto dto = new() { UniqueName = "Welcome" };
    _templateQuerier.Setup(x => x.ReadAsync(It.IsAny<Template>(), _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceTemplateResult result = await _handler.HandleAsync(new CreateOrReplaceTemplateCommand(payload, Id: null), _cancellationToken);

    Assert.True(result.Created);
    Assert.Same(dto, result.Template);
    _permissionService.Verify(x => x.CheckAsync(Actions.CreateTemplate, _cancellationToken), Times.Once);
    _templateManager.Verify(x => x.SaveAsync(It.Is<Template>(t => t.UniqueName.Value == "Welcome" && t.Subject!.Value == "Welcome!"), _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should replace an existing template when found.")]
  public async Task Given_ExistingTemplate_When_HandleAsync_Then_Replaced()
  {
    Guid id = Guid.NewGuid();
    TemplateId templateId = new(realmId: null, id);
    Template existing = new(templateId, new UniqueName(_uniqueNameSettings, "OldName"), TemplateContent.PlainText("Old"));
    CreateOrReplaceTemplatePayload payload = new()
    {
      UniqueName = "NewName",
      Content = new TemplateContentDto(MediaTypeNames.Text.Html, "<p>New</p>")
    };
    TemplateDto dto = new() { Id = id, UniqueName = "NewName" };

    _templateRepository.Setup(x => x.LoadAsync(templateId, _cancellationToken)).ReturnsAsync(existing);
    _templateQuerier.Setup(x => x.ReadAsync(existing, _cancellationToken)).ReturnsAsync(dto);

    CreateOrReplaceTemplateResult result = await _handler.HandleAsync(new CreateOrReplaceTemplateCommand(payload, id), _cancellationToken);

    Assert.False(result.Created);
    Assert.Same(dto, result.Template);
    Assert.Equal("NewName", existing.UniqueName.Value);
    Assert.Equal(MediaTypeNames.Text.Html, existing.Content.Type);
    _permissionService.Verify(x => x.CheckAsync(Actions.Update, existing, _cancellationToken), Times.Once);
    _templateManager.Verify(x => x.SaveAsync(existing, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw ValidationException when payload is invalid.")]
  public async Task Given_InvalidPayload_When_HandleAsync_Then_ValidationException()
  {
    CreateOrReplaceTemplatePayload payload = new() { UniqueName = "" };

    await Assert.ThrowsAsync<ValidationException>(
      () => _handler.HandleAsync(new CreateOrReplaceTemplateCommand(payload, Id: null), _cancellationToken));
  }
}
