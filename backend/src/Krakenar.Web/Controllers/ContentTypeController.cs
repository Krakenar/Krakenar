using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Search;
using Krakenar.Web.Models.ContentType;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/contents/types")]
public sealed class ContentTypeController : ControllerBase
{
  private const string GetByIdRoute = "GetContentType";

  private readonly IContentTypeService _contentTypeService;

  public ContentTypeController(IContentTypeService contentTypeService)
  {
    _contentTypeService = contentTypeService;
  }

  [HttpPost]
  public async Task<ActionResult<ContentTypeDto>> CreateAsync([FromBody] CreateOrReplaceContentTypePayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceContentTypeResult result = await _contentTypeService.CreateOrReplaceAsync(payload, id: null, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}")]
  public async Task<ActionResult<ContentTypeDto>> DeleteAsync(Guid id, CancellationToken cancellationToken)
  {
    ContentTypeDto contentType = await _contentTypeService.DeleteAsync(id, new RequestOptions(cancellationToken));
    return Ok(contentType);
  }

  [HttpGet("{id}", Name = GetByIdRoute)]
  public async Task<ActionResult<ContentTypeDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    ContentTypeDto? contentType = await _contentTypeService.ReadAsync(id, uniqueName: null, new RequestOptions(cancellationToken));
    return contentType is null ? NotFound() : Ok(contentType);
  }

  [HttpGet("name:{uniqueName}")]
  public async Task<ActionResult<ContentTypeDto>> ReadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    QueryParameterValidator.ValidateIdentifier(uniqueName);
    ContentTypeDto? contentType = await _contentTypeService.ReadAsync(id: null, uniqueName, new RequestOptions(cancellationToken));
    return contentType is null ? NotFound() : Ok(contentType);
  }

  [HttpPut("{id}")]
  public async Task<ActionResult<ContentTypeDto>> ReplaceAsync(Guid id, [FromBody] CreateOrReplaceContentTypePayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceContentTypeResult result = await _contentTypeService.CreateOrReplaceAsync(payload, id, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpGet]
  public async Task<ActionResult<SearchResults<ContentTypeDto>>> SearchAsync([FromQuery] SearchContentTypesParameters parameters, CancellationToken cancellationToken)
  {
    SearchContentTypesPayload payload = parameters.ToPayload();
    SearchResults<ContentTypeDto> contentTypes = await _contentTypeService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(contentTypes);
  }

  [HttpPatch("{id}")]
  public async Task<ActionResult<ContentTypeDto>> UpdateAsync(Guid id, [FromBody] UpdateContentTypePayload payload, CancellationToken cancellationToken)
  {
    ContentTypeDto contentType = await _contentTypeService.UpdateAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(contentType);
  }

  private ActionResult<ContentTypeDto> ToActionResult(CreateOrReplaceContentTypeResult result) => result.Created
    ? CreatedAtRoute(GetByIdRoute, new { id = result.ContentType.Id }, result.ContentType)
    : Ok(result.ContentType);
}
