using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Web.Models.Content;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/contents")]
public sealed class ContentController : ControllerBase
{
  private const string GetByIdRoute = "GetContent";

  private readonly IContentService _contentService;

  public ContentController(IContentService contentService)
  {
    _contentService = contentService;
  }

  [HttpPost]
  public async Task<ActionResult<ContentDto>> CreateAsync([FromBody] CreateOrReplaceContentPayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceContentResult result = await _contentService.CreateOrReplaceAsync(payload, id: null, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}")]
  public async Task<ActionResult<ContentDto>> DeleteAsync(Guid id, string? language, CancellationToken cancellationToken)
  {
    if (!string.IsNullOrEmpty(language))
    {
      QueryParameterValidator.ValidateIdOrLocale(language);
    }

    ContentDto content = await _contentService.DeleteAsync(id, language, new RequestOptions(cancellationToken));
    return Ok(content);
  }

  [HttpPost("{id}/publish")]
  public async Task<ActionResult<ContentDto>> PublishAsync(Guid id, string? language, CancellationToken cancellationToken)
  {
    if (!string.IsNullOrEmpty(language))
    {
      QueryParameterValidator.ValidateIdOrLocale(language);
    }

    ContentDto content = await _contentService.PublishAsync(id, language, new RequestOptions(cancellationToken));
    return Ok(content);
  }

  [HttpGet("{id}", Name = GetByIdRoute)]
  public async Task<ActionResult<ContentDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    ContentDto? content = await _contentService.ReadAsync(id, new RequestOptions(cancellationToken));
    return content is null ? NotFound() : Ok(content);
  }

  [HttpPut("{id}")]
  public async Task<ActionResult<ContentDto>> ReplaceAsync(Guid id, [FromBody] CreateOrReplaceContentPayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceContentResult result = await _contentService.CreateOrReplaceAsync(payload, id, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpPut("{id}/locales/{language}")]
  public async Task<ActionResult<ContentDto>> SaveLocaleAsync(Guid id, string language, [FromBody] SaveContentLocalePayload payload, CancellationToken cancellationToken)
  {
    QueryParameterValidator.ValidateIdOrLocale(language);
    ContentDto content = await _contentService.SaveLocaleAsync(id, language, payload, new RequestOptions(cancellationToken));
    return Ok(content);
  }

  [HttpGet]
  public async Task<ActionResult<SearchResults<ContentLocaleDto>>> SearchAsync([FromQuery] SearchContentLocalesParameters parameters, CancellationToken cancellationToken)
  {
    SearchContentLocalesPayload payload = parameters.ToPayload();
    SearchResults<ContentLocaleDto> locales = await _contentService.SearchLocalesAsync(payload, new RequestOptions(cancellationToken));
    return Ok(locales);
  }

  [HttpPost("{id}/unpublish")]
  public async Task<ActionResult<ContentDto>> UnpublishAsync(Guid id, string? language, CancellationToken cancellationToken)
  {
    if (!string.IsNullOrEmpty(language))
    {
      QueryParameterValidator.ValidateIdOrLocale(language);
    }

    ContentDto content = await _contentService.UnpublishAsync(id, language, new RequestOptions(cancellationToken));
    return Ok(content);
  }

  private ActionResult<ContentDto> ToActionResult(CreateOrReplaceContentResult result) => result.Created
    ? CreatedAtRoute(GetByIdRoute, new { id = result.Content.Id }, result.Content)
    : Ok(result.Content);
}
