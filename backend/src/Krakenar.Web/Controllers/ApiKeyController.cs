using Krakenar.Contracts;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Search;
using Krakenar.Web.Models.ApiKey;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/keys")]
public class ApiKeyController : ControllerBase
{
  protected virtual IApiKeyService ApiKeyService { get; }

  public ApiKeyController(IApiKeyService apiKeyService)
  {
    ApiKeyService = apiKeyService;
  }

  [HttpPut("{id}/roles/{role}")]
  public virtual async Task<ActionResult<ApiKeyDto>> AssignRoleAsync(Guid id, string role, CancellationToken cancellationToken)
  {
    ApiKeyDto apiKey = await ApiKeyService.AssignRoleAsync(id, role, new RequestOptions(cancellationToken));
    return Ok(apiKey);
  }

  [HttpPost("authenticate")]
  public virtual async Task<ActionResult<ApiKeyDto>> AuthenticateAsync([FromBody] AuthenticateApiKeyPayload payload, CancellationToken cancellationToken)
  {
    ApiKeyDto apiKey = await ApiKeyService.AuthenticateAsync(payload, new RequestOptions(cancellationToken));
    return Ok(apiKey);
  }

  [HttpPost]
  public virtual async Task<ActionResult<ApiKeyDto>> CreateAsync([FromBody] CreateOrReplaceApiKeyPayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceApiKeyResult result = await ApiKeyService.CreateOrReplaceAsync(payload, id: null, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}")]
  public virtual async Task<ActionResult<ApiKeyDto>> DeleteAsync(Guid id, CancellationToken cancellationToken)
  {
    ApiKeyDto apiKey = await ApiKeyService.DeleteAsync(id, new RequestOptions(cancellationToken));
    return Ok(apiKey);
  }

  [HttpGet("{id}")]
  public virtual async Task<ActionResult<ApiKeyDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    ApiKeyDto? apiKey = await ApiKeyService.ReadAsync(id, new RequestOptions(cancellationToken));
    return apiKey is null ? NotFound() : Ok(apiKey);
  }

  [HttpPut("{id}")]
  public virtual async Task<ActionResult<ApiKeyDto>> ReplaceAsync(Guid id, [FromBody] CreateOrReplaceApiKeyPayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceApiKeyResult result = await ApiKeyService.CreateOrReplaceAsync(payload, id, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpGet]
  public virtual async Task<ActionResult<SearchResults<ApiKeyDto>>> SearchAsync([FromQuery] SearchApiKeysParameters parameters, CancellationToken cancellationToken)
  {
    SearchApiKeysPayload payload = parameters.ToPayload();
    SearchResults<ApiKeyDto> apiKeys = await ApiKeyService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(apiKeys);
  }

  [HttpDelete("{id}/roles/{role}")]
  public virtual async Task<ActionResult<ApiKeyDto>> UnassignRoleAsync(Guid id, string role, CancellationToken cancellationToken)
  {
    ApiKeyDto apiKey = await ApiKeyService.UnassignRoleAsync(id, role, new RequestOptions(cancellationToken));
    return Ok(apiKey);
  }

  [HttpPatch("{id}")]
  public virtual async Task<ActionResult<ApiKeyDto>> UpdateAsync(Guid id, [FromBody] UpdateApiKeyPayload payload, CancellationToken cancellationToken)
  {
    ApiKeyDto apiKey = await ApiKeyService.UpdateAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(apiKey);
  }

  protected virtual ActionResult<ApiKeyDto> ToActionResult(CreateOrReplaceApiKeyResult result)
  {
    if (result.Created)
    {
      Uri location = new($"{Request.Scheme}://{Request.Host}/api/keys/{result.ApiKey.Id}", UriKind.Absolute);
      return Created(location, result.ApiKey);
    }

    return Ok(result.ApiKey);
  }
}
