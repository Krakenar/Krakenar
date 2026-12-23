using Krakenar.Contracts.Contents;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
public class PublishedContentController : ControllerBase
{
  private readonly IPublishedContentService _publishedContentService;

  public PublishedContentController(IPublishedContentService publishedContentService)
  {
    _publishedContentService = publishedContentService;
  }

  [HttpGet("/contents/{id}/published")]
  public async Task<ActionResult<PublishedContentDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    PublishedContentDto? content = await _publishedContentService.ReadAsync(id, cancellationToken);
    return content is null ? NotFound() : Ok(content);
  }
}
