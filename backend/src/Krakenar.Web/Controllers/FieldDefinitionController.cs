using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/contents/types/{contentTypeId}/fields")]
public sealed class FieldDefinitionController : ControllerBase
{
  private readonly IFieldDefinitionService _fieldDefinitionService;

  public FieldDefinitionController(IFieldDefinitionService fieldDefinitionService)
  {
    _fieldDefinitionService = fieldDefinitionService;
  }

  [HttpPost]
  public async Task<ActionResult<ContentTypeDto>> CreateAsync(Guid contentTypeId, [FromBody] CreateOrReplaceFieldDefinitionPayload payload, CancellationToken cancellationToken)
  {
    ContentTypeDto contentType = await _fieldDefinitionService.CreateOrReplaceAsync(contentTypeId, payload, fieldId: null, new RequestOptions(cancellationToken));
    return Ok(contentType);
  }

  [HttpDelete("{fieldId}")]
  public async Task<ActionResult<ContentTypeDto>> DeleteAsync(Guid contentTypeId, Guid fieldId, CancellationToken cancellationToken)
  {
    ContentTypeDto contentType = await _fieldDefinitionService.DeleteAsync(contentTypeId, fieldId, new RequestOptions(cancellationToken));
    return Ok(contentType);
  }

  [HttpPut("{fieldId}")]
  public async Task<ActionResult<ContentTypeDto>> ReplaceAsync(Guid contentTypeId, Guid fieldId, [FromBody] CreateOrReplaceFieldDefinitionPayload payload, CancellationToken cancellationToken)
  {
    ContentTypeDto contentType = await _fieldDefinitionService.CreateOrReplaceAsync(contentTypeId, payload, fieldId, new RequestOptions(cancellationToken));
    return Ok(contentType);
  }

  [HttpPost("swap")]
  public async Task<ActionResult<ContentTypeDto>> SwapAsync(Guid contentTypeId, [FromBody] SwapFieldDefinitionsPayload payload, CancellationToken cancellationToken)
  {
    ContentTypeDto contentType = await _fieldDefinitionService.SwapAsync(contentTypeId, payload, new RequestOptions(cancellationToken));
    return Ok(contentType);
  }

  [HttpPatch("{fieldId}")]
  public async Task<ActionResult<ContentTypeDto>> UpdateAsync(Guid contentTypeId, Guid fieldId, [FromBody] UpdateFieldDefinitionPayload payload, CancellationToken cancellationToken)
  {
    ContentTypeDto contentType = await _fieldDefinitionService.UpdateAsync(contentTypeId, fieldId, payload, new RequestOptions(cancellationToken));
    return Ok(contentType);
  }
}
