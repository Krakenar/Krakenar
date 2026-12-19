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
  public async Task<ActionResult<ContentDto>> CreateAsync([FromBody] CreateContentPayload payload, CancellationToken cancellationToken)
  {
    ContentDto content = await _contentService.CreateAsync(payload, new RequestOptions(cancellationToken));
    return CreatedAtRoute(GetByIdRoute, new { id = content.Id }, content);
  }

  [HttpDelete("{id}")]
  public async Task<ActionResult<ContentDto>> DeleteAsync(Guid id, string? language, CancellationToken cancellationToken)
  {
    ContentDto content = await _contentService.DeleteAsync(id, language, new RequestOptions(cancellationToken));
    return Ok(content);
  }

  [HttpGet("{id}", Name = GetByIdRoute)]
  public async Task<ActionResult<ContentDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    ContentDto? content = await _contentService.ReadAsync(id, new RequestOptions(cancellationToken));
    return content is null ? NotFound() : Ok(content);
  }

  [HttpPut("{id}")]
  public async Task<ActionResult<ContentDto>> SaveLocaleAsync(Guid id, [FromBody] SaveContentLocalePayload payload, string? language, CancellationToken cancellationToken)
  {
    ContentDto content = await _contentService.SaveLocaleAsync(id, payload, language, new RequestOptions(cancellationToken));
    return Ok(content);
  }

  [HttpGet]
  public async Task<ActionResult<SearchResults<ContentLocaleDto>>> SearchAsync([FromQuery] SearchContentLocalesParameters parameters, CancellationToken cancellationToken)
  {
    SearchContentLocalesPayload payload = parameters.ToPayload();
    SearchResults<ContentLocaleDto> locales = await _contentService.SearchLocalesAsync(payload, new RequestOptions(cancellationToken));
    return Ok(locales);
  }
}
