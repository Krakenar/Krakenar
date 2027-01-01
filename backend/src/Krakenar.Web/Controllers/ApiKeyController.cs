using Krakenar.Contracts;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Search;
using Krakenar.Web.Models.ApiKey;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/keys")]
public sealed class ApiKeyController : ControllerBase
{
  private const string GetByIdRoute = "GetApiKey";

  private readonly IApiKeyService _apiKeyService;

  public ApiKeyController(IApiKeyService apiKeyService)
  {
    _apiKeyService = apiKeyService;
  }

  [HttpPut("{id}/roles/{role}")]
  public async Task<ActionResult<ApiKeyDto>> AssignRoleAsync(Guid id, string role, CancellationToken cancellationToken)
  {
    QueryParameterValidator.ValidateIdOrUniqueName(role);
    ApiKeyDto apiKey = await _apiKeyService.AssignRoleAsync(id, role, new RequestOptions(cancellationToken));
    return Ok(apiKey);
  }

  [HttpPost("authenticate")]
  [EnableRateLimiting(RateLimitingPolicies.Authentication)]
  public async Task<ActionResult<ApiKeyDto>> AuthenticateAsync([FromBody] AuthenticateApiKeyPayload payload, CancellationToken cancellationToken)
  {
    ApiKeyDto apiKey = await _apiKeyService.AuthenticateAsync(payload, new RequestOptions(cancellationToken));
    return Ok(apiKey);
  }

  [HttpPost]
  public async Task<ActionResult<ApiKeyDto>> CreateAsync([FromBody] CreateOrReplaceApiKeyPayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceApiKeyResult result = await _apiKeyService.CreateOrReplaceAsync(payload, id: null, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}")]
  public async Task<ActionResult<ApiKeyDto>> DeleteAsync(Guid id, CancellationToken cancellationToken)
  {
    ApiKeyDto apiKey = await _apiKeyService.DeleteAsync(id, new RequestOptions(cancellationToken));
    return Ok(apiKey);
  }

  [HttpGet("{id}", Name = GetByIdRoute)]
  public async Task<ActionResult<ApiKeyDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    ApiKeyDto? apiKey = await _apiKeyService.ReadAsync(id, new RequestOptions(cancellationToken));
    return apiKey is null ? NotFound() : Ok(apiKey);
  }

  [HttpPut("{id}")]
  public async Task<ActionResult<ApiKeyDto>> ReplaceAsync(Guid id, [FromBody] CreateOrReplaceApiKeyPayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceApiKeyResult result = await _apiKeyService.CreateOrReplaceAsync(payload, id, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpGet]
  public async Task<ActionResult<SearchResults<ApiKeyDto>>> SearchAsync([FromQuery] SearchApiKeysParameters parameters, CancellationToken cancellationToken)
  {
    SearchApiKeysPayload payload = parameters.ToPayload();
    SearchResults<ApiKeyDto> apiKeys = await _apiKeyService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(apiKeys);
  }

  [HttpDelete("{id}/roles/{role}")]
  public async Task<ActionResult<ApiKeyDto>> UnassignRoleAsync(Guid id, string role, CancellationToken cancellationToken)
  {
    QueryParameterValidator.ValidateIdOrUniqueName(role);
    ApiKeyDto apiKey = await _apiKeyService.UnassignRoleAsync(id, role, new RequestOptions(cancellationToken));
    return Ok(apiKey);
  }

  [HttpPatch("{id}")]
  public async Task<ActionResult<ApiKeyDto>> UpdateAsync(Guid id, [FromBody] UpdateApiKeyPayload payload, CancellationToken cancellationToken)
  {
    ApiKeyDto apiKey = await _apiKeyService.UpdateAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(apiKey);
  }

  private ActionResult<ApiKeyDto> ToActionResult(CreateOrReplaceApiKeyResult result) => result.Created
    ? CreatedAtRoute(GetByIdRoute, new { id = result.ApiKey.Id }, result.ApiKey)
    : Ok(result.ApiKey);
}
