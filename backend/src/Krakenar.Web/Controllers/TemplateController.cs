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
public class TemplateController : ControllerBase
{
  protected virtual ITemplateService TemplateService { get; }

  public TemplateController(ITemplateService templateService)
  {
    TemplateService = templateService;
  }

  [HttpPost]
  public virtual async Task<ActionResult<TemplateDto>> CreateAsync([FromBody] CreateOrReplaceTemplatePayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceTemplateResult result = await TemplateService.CreateOrReplaceAsync(payload, id: null, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}")]
  public virtual async Task<ActionResult<TemplateDto>> DeleteAsync(Guid id, CancellationToken cancellationToken)
  {
    TemplateDto template = await TemplateService.DeleteAsync(id, new RequestOptions(cancellationToken));
    return Ok(template);
  }

  [HttpGet("{id}")]
  public virtual async Task<ActionResult<TemplateDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    TemplateDto? template = await TemplateService.ReadAsync(id, uniqueName: null, new RequestOptions(cancellationToken));
    return template is null ? NotFound() : Ok(template);
  }

  [HttpGet("name:{uniqueName}")]
  public virtual async Task<ActionResult<TemplateDto>> ReadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    TemplateDto? template = await TemplateService.ReadAsync(id: null, uniqueName, new RequestOptions(cancellationToken));
    return template is null ? NotFound() : Ok(template);
  }

  [HttpPut("{id}")]
  public virtual async Task<ActionResult<TemplateDto>> ReplaceAsync(Guid id, [FromBody] CreateOrReplaceTemplatePayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceTemplateResult result = await TemplateService.CreateOrReplaceAsync(payload, id, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpGet]
  public virtual async Task<ActionResult<SearchResults<TemplateDto>>> SearchAsync([FromQuery] SearchTemplatesParameters parameters, CancellationToken cancellationToken)
  {
    SearchTemplatesPayload payload = parameters.ToPayload();
    SearchResults<TemplateDto> templates = await TemplateService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(templates);
  }

  [HttpPatch("{id}")]
  public virtual async Task<ActionResult<TemplateDto>> UpdateAsync(Guid id, [FromBody] UpdateTemplatePayload payload, CancellationToken cancellationToken)
  {
    TemplateDto template = await TemplateService.UpdateAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(template);
  }

  protected virtual ActionResult<TemplateDto> ToActionResult(CreateOrReplaceTemplateResult result)
  {
    if (result.Created)
    {
      Uri location = new($"{Request.Scheme}://{Request.Host}/api/templates/{result.Template.Id}", UriKind.Absolute);
      return Created(location, result.Template);
    }

    return Ok(result.Template);
  }
}
