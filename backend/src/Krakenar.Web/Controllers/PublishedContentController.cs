using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Web.Models.PublishedContent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[AllowAnonymous]
[ApiController]
[Route("api/contents")]
public class PublishedContentController : ControllerBase
{
  private readonly IPublishedContentService _publishedContentService;

  public PublishedContentController(IPublishedContentService publishedContentService)
  {
    _publishedContentService = publishedContentService;
  }

  [HttpGet("{id}/published")]
  public async Task<ActionResult<PublishedContentDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    PublishedContentDto? content = await _publishedContentService.ReadAsync(id, key: null, new RequestOptions(cancellationToken));
    return content is null ? NotFound() : Ok(content);
  }

  [HttpGet("types/{contentType}/published/name:{uniqueName}")]
  public async Task<ActionResult<PublishedContentDto>> ReadAsync(string contentType, string uniqueName, string? language, CancellationToken cancellationToken)
  {
    QueryParameterValidator.ValidateIdentifier(contentType);
    QueryParameterValidator.ValidateUniqueName(uniqueName);
    if (!string.IsNullOrEmpty(language))
    {
      QueryParameterValidator.ValidateIdOrLocale(language);
    }

    PublishedContentKey key = new(contentType, uniqueName, language);
    PublishedContentDto? content = await _publishedContentService.ReadAsync(id: null, key, new RequestOptions(cancellationToken));
    return content is null ? NotFound() : Ok(content);
  }

  [HttpGet("published")]
  public async Task<ActionResult<SearchResults<PublishedContentLocaleDto>>> SearchAsync([FromQuery] SearchPublishedContentsParameters parameters, CancellationToken cancellationToken)
  {
    SearchPublishedContentsPayload payload = parameters.ToPayload();
    SearchResults<PublishedContentLocaleDto> contents = await _publishedContentService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(contents);
  }
}
