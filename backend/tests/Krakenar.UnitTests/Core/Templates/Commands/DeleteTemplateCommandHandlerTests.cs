using Krakenar.Contracts.Templates;
using Krakenar.Core.Actors;
using Krakenar.Core.Permissions;
using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Templates.Commands;

[Trait(Traits.Category, Categories.Unit)]
public class DeleteTemplateCommandHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly DateTime _now = new(2026, 12, 10, 23, 0, 0, DateTimeKind.Utc);
  private readonly ActingParty _party = new(ActorId.System, Subject: null);
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<IPermissionService> _permissionService = new();
  private readonly Mock<ITemplateQuerier> _templateQuerier = new();
  private readonly Mock<ITemplateRepository> _templateRepository = new();

  private readonly DeleteTemplateCommandHandler _handler;

  public DeleteTemplateCommandHandlerTests()
  {
    _cancellationToken = default;
    _handler = new DeleteTemplateCommandHandler(
      _applicationContext.Object,
      _permissionService.Object,
      _templateQuerier.Object,
      _templateRepository.Object);

    _applicationContext.SetupGet(x => x.Timestamp).Returns(_now);
    _applicationContext.SetupGet(x => x.Party).Returns(_party);
    _permissionService.Setup(x => x.CheckAsync(Actions.Delete, It.IsAny<Template>(), _cancellationToken)).Returns(Task.CompletedTask);
  }

  [Fact(DisplayName = "HandleAsync: it should delete the template and return the DTO.")]
  public async Task Given_Template_When_HandleAsync_Then_Deleted()
  {
    Guid id = Guid.NewGuid();
    TemplateId templateId = new(realmId: null, id);
    Template template = new(templateId, new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    TemplateDto dto = new() { Id = id, UniqueName = "Welcome" };

    _templateRepository.Setup(x => x.LoadAsync(templateId, _cancellationToken)).ReturnsAsync(template);
    _templateQuerier.Setup(x => x.ReadAsync(template, _cancellationToken)).ReturnsAsync(dto);

    TemplateDto result = await _handler.HandleAsync(new DeleteTemplateCommand(id), _cancellationToken);

    Assert.Same(dto, result);
    Assert.True(template.IsDeleted);
    _permissionService.Verify(x => x.CheckAsync(Actions.Delete, template, _cancellationToken), Times.Once);
    _templateRepository.Verify(x => x.SaveAsync(template, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "HandleAsync: it should throw EntityNotFoundException when template is not found.")]
  public async Task Given_NotFound_When_HandleAsync_Then_EntityNotFoundException()
  {
    _templateRepository.Setup(x => x.LoadAsync(It.IsAny<TemplateId>(), _cancellationToken)).ReturnsAsync((Template?)null);

    await Assert.ThrowsAsync<EntityNotFoundException>(
      () => _handler.HandleAsync(new DeleteTemplateCommand(Guid.NewGuid()), _cancellationToken));

    _templateRepository.Verify(x => x.SaveAsync(It.IsAny<Template>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
