using FluentValidation;
using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Templates;
using Moq;
using MediaTypeNames = System.Net.Mime.MediaTypeNames;

namespace Krakenar.Core.Templates.Queries;

[Trait(Traits.Category, Categories.Unit)]
public class TemplateQueryHandlerTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Mock<ITemplateQuerier> _templateQuerier = new();

  public TemplateQueryHandlerTests()
  {
    _cancellationToken = default;
  }

  [Fact(DisplayName = "ReadTemplate: it should return the template found by Id or UniqueName.")]
  public async Task Given_FoundTemplate_When_Read_Then_Returned()
  {
    Guid id = Guid.NewGuid();
    TemplateDto expected = new() { Id = id, UniqueName = "Welcome" };
    _templateQuerier.Setup(x => x.ReadAsync(id, _cancellationToken)).ReturnsAsync(expected);
    _templateQuerier.Setup(x => x.ReadAsync("Welcome", _cancellationToken)).ReturnsAsync(expected);

    ReadTemplateQueryHandler handler = new(_templateQuerier.Object);
    TemplateDto? result = await handler.HandleAsync(new ReadTemplateQuery(id, "Welcome"), _cancellationToken);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "ReadTemplate: it should throw TooManyResultsException when Id and UniqueName match different templates.")]
  public async Task Given_MultipleMatches_When_Read_Then_TooManyResultsException()
  {
    Guid id1 = Guid.NewGuid();
    Guid id2 = Guid.NewGuid();
    _templateQuerier.Setup(x => x.ReadAsync(id1, _cancellationToken)).ReturnsAsync(new TemplateDto { Id = id1 });
    _templateQuerier.Setup(x => x.ReadAsync("Other", _cancellationToken)).ReturnsAsync(new TemplateDto { Id = id2 });

    ReadTemplateQueryHandler handler = new(_templateQuerier.Object);

    await Assert.ThrowsAsync<TooManyResultsException<TemplateDto>>(
      () => handler.HandleAsync(new ReadTemplateQuery(id1, "Other"), _cancellationToken));
  }

  [Fact(DisplayName = "SearchTemplates: it should validate payload and return search results.")]
  public async Task Given_ValidPayload_When_Search_Then_ResultsReturned()
  {
    SearchTemplatesPayload payload = new() { ContentType = MediaTypeNames.Text.Html };
    SearchResults<TemplateDto> expected = new([new TemplateDto { UniqueName = "Welcome" }], 1);
    _templateQuerier.Setup(x => x.SearchAsync(payload, _cancellationToken)).ReturnsAsync(expected);

    SearchTemplatesQueryHandler handler = new(_templateQuerier.Object);
    SearchResults<TemplateDto> result = await handler.HandleAsync(new SearchTemplatesQuery(payload), _cancellationToken);

    Assert.Same(expected, result);
  }

  [Fact(DisplayName = "SearchTemplates: it should throw ValidationException when ContentType is unsupported.")]
  public async Task Given_InvalidContentType_When_Search_Then_ValidationException()
  {
    SearchTemplatesPayload payload = new() { ContentType = "application/json" };
    SearchTemplatesQueryHandler handler = new(_templateQuerier.Object);

    await Assert.ThrowsAsync<ValidationException>(
      () => handler.HandleAsync(new SearchTemplatesQuery(payload), _cancellationToken));
  }
}
