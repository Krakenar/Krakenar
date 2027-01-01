using Krakenar.Core.Settings;
using Moq;

namespace Krakenar.Core.Templates;

[Trait(Traits.Category, Categories.Unit)]
public class TemplateManagerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly UniqueNameSettings _uniqueNameSettings = new();

  private readonly Mock<IApplicationContext> _applicationContext = new();
  private readonly Mock<ITemplateQuerier> _templateQuerier = new();
  private readonly Mock<ITemplateRepository> _templateRepository = new();

  private readonly TemplateManager _manager;

  public TemplateManagerTests()
  {
    _cancellationToken = default;
    _manager = new TemplateManager(_applicationContext.Object, _templateQuerier.Object, _templateRepository.Object);
  }

  [Fact(DisplayName = "SaveAsync: it should save the template when no unique name conflict exists.")]
  public async Task Given_NoConflict_When_SaveAsync_Then_Saved()
  {
    Template template = new(TemplateId.NewId(null), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    _templateQuerier.Setup(x => x.FindIdAsync("Welcome", _cancellationToken)).ReturnsAsync((TemplateId?)null);

    await _manager.SaveAsync(template, _cancellationToken);

    _templateRepository.Verify(x => x.SaveAsync(template, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "SaveAsync: it should throw UniqueNameAlreadyUsedException when another template uses the same unique name.")]
  public async Task Given_Conflict_When_SaveAsync_Then_UniqueNameAlreadyUsedException()
  {
    Template template = new(TemplateId.NewId(null), new UniqueName(_uniqueNameSettings, "Welcome"), TemplateContent.PlainText("Hi"));
    TemplateId conflictId = TemplateId.NewId(null);
    _templateQuerier.Setup(x => x.FindIdAsync("Welcome", _cancellationToken)).ReturnsAsync(conflictId);

    await Assert.ThrowsAsync<UniqueNameAlreadyUsedException>(() => _manager.SaveAsync(template, _cancellationToken));

    _templateRepository.Verify(x => x.SaveAsync(It.IsAny<Template>(), It.IsAny<CancellationToken>()), Times.Never);
  }
}
