using Krakenar.Contracts;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Search;
using Krakenar.Web.Models.FieldType;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/fields/types")]
public sealed class FieldTypeController : ControllerBase
{
  private const string GetByIdRoute = "GetFieldType";

  private readonly IFieldTypeService _fieldTypeService;

  public FieldTypeController(IFieldTypeService fieldTypeService)
  {
    _fieldTypeService = fieldTypeService;
  }

  [HttpPost]
  public async Task<ActionResult<FieldTypeDto>> CreateAsync([FromBody] CreateOrReplaceFieldTypePayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceFieldTypeResult result = await _fieldTypeService.CreateOrReplaceAsync(payload, id: null, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}")]
  public async Task<ActionResult<FieldTypeDto>> DeleteAsync(Guid id, CancellationToken cancellationToken)
  {
    FieldTypeDto fieldType = await _fieldTypeService.DeleteAsync(id, new RequestOptions(cancellationToken));
    return Ok(fieldType);
  }

  [HttpGet("{id}", Name = GetByIdRoute)]
  public async Task<ActionResult<FieldTypeDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    FieldTypeDto? fieldType = await _fieldTypeService.ReadAsync(id, uniqueName: null, new RequestOptions(cancellationToken));
    return fieldType is null ? NotFound() : Ok(fieldType);
  }

  [HttpGet("name:{uniqueName}")]
  public async Task<ActionResult<FieldTypeDto>> ReadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    QueryParameterValidator.ValidateUniqueName(uniqueName);
    FieldTypeDto? fieldType = await _fieldTypeService.ReadAsync(id: null, uniqueName, new RequestOptions(cancellationToken));
    return fieldType is null ? NotFound() : Ok(fieldType);
  }

  [HttpPut("{id}")]
  public async Task<ActionResult<FieldTypeDto>> ReplaceAsync(Guid id, [FromBody] CreateOrReplaceFieldTypePayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceFieldTypeResult result = await _fieldTypeService.CreateOrReplaceAsync(payload, id, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpGet]
  public async Task<ActionResult<SearchResults<FieldTypeDto>>> SearchAsync([FromQuery] SearchFieldTypesParameters parameters, CancellationToken cancellationToken)
  {
    SearchFieldTypesPayload payload = parameters.ToPayload();
    SearchResults<FieldTypeDto> fieldTypes = await _fieldTypeService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(fieldTypes);
  }

  [HttpPatch("{id}")]
  public async Task<ActionResult<FieldTypeDto>> UpdateAsync(Guid id, [FromBody] UpdateFieldTypePayload payload, CancellationToken cancellationToken)
  {
    FieldTypeDto fieldType = await _fieldTypeService.UpdateAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(fieldType);
  }

  private ActionResult<FieldTypeDto> ToActionResult(CreateOrReplaceFieldTypeResult result) => result.Created
    ? CreatedAtRoute(GetByIdRoute, new { id = result.FieldType.Id }, result.FieldType)
    : Ok(result.FieldType);
}
