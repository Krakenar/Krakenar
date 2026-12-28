using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Templates;
using Krakenar.Web.Models.Template;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/templates")]
public sealed class TemplateController : ControllerBase
{
  private const string GetByIdRoute = "GetTemplate";

  private readonly ITemplateService _templateService;

  public TemplateController(ITemplateService templateService)
  {
    _templateService = templateService;
  }

  [HttpPost]
  public async Task<ActionResult<TemplateDto>> CreateAsync([FromBody] CreateOrReplaceTemplatePayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceTemplateResult result = await _templateService.CreateOrReplaceAsync(payload, id: null, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}")]
  public async Task<ActionResult<TemplateDto>> DeleteAsync(Guid id, CancellationToken cancellationToken)
  {
    TemplateDto template = await _templateService.DeleteAsync(id, new RequestOptions(cancellationToken));
    return Ok(template);
  }

  [HttpGet("{id}", Name = GetByIdRoute)]
  public async Task<ActionResult<TemplateDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    TemplateDto? template = await _templateService.ReadAsync(id, uniqueName: null, new RequestOptions(cancellationToken));
    return template is null ? NotFound() : Ok(template);
  }

  [HttpGet("name:{uniqueName}")]
  public async Task<ActionResult<TemplateDto>> ReadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    QueryParameterValidator.ValidateUniqueName(uniqueName);
    TemplateDto? template = await _templateService.ReadAsync(id: null, uniqueName, new RequestOptions(cancellationToken));
    return template is null ? NotFound() : Ok(template);
  }

  [HttpPut("{id}")]
  public async Task<ActionResult<TemplateDto>> ReplaceAsync(Guid id, [FromBody] CreateOrReplaceTemplatePayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceTemplateResult result = await _templateService.CreateOrReplaceAsync(payload, id, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpGet]
  public async Task<ActionResult<SearchResults<TemplateDto>>> SearchAsync([FromQuery] SearchTemplatesParameters parameters, CancellationToken cancellationToken)
  {
    SearchTemplatesPayload payload = parameters.ToPayload();
    SearchResults<TemplateDto> templates = await _templateService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(templates);
  }

  [HttpPatch("{id}")]
  public async Task<ActionResult<TemplateDto>> UpdateAsync(Guid id, [FromBody] UpdateTemplatePayload payload, CancellationToken cancellationToken)
  {
    TemplateDto template = await _templateService.UpdateAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(template);
  }

  private ActionResult<TemplateDto> ToActionResult(CreateOrReplaceTemplateResult result) => result.Created
    ? CreatedAtRoute(GetByIdRoute, new { id = result.Template.Id }, result.Template)
    : Ok(result.Template);
}
