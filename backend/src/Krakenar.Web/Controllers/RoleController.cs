using Krakenar.Contracts;
using Krakenar.Contracts.Roles;
using Krakenar.Contracts.Search;
using Krakenar.Web.Models.Role;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/roles")]
public sealed class RoleController : ControllerBase
{
  private const string GetByIdRoute = "GetRole";

  private readonly IRoleService _roleService;

  public RoleController(IRoleService roleService)
  {
    _roleService = roleService;
  }

  [HttpPost]
  public async Task<ActionResult<RoleDto>> CreateAsync([FromBody] CreateOrReplaceRolePayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceRoleResult result = await _roleService.CreateOrReplaceAsync(payload, id: null, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}")]
  public async Task<ActionResult<RoleDto>> DeleteAsync(Guid id, CancellationToken cancellationToken)
  {
    RoleDto role = await _roleService.DeleteAsync(id, new RequestOptions(cancellationToken));
    return Ok(role);
  }

  [HttpGet("{id}", Name = GetByIdRoute)]
  public async Task<ActionResult<RoleDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    RoleDto? role = await _roleService.ReadAsync(id, uniqueName: null, new RequestOptions(cancellationToken));
    return role is null ? NotFound() : Ok(role);
  }

  [HttpGet("name:{uniqueName}")]
  public async Task<ActionResult<RoleDto>> ReadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    QueryParameterValidator.ValidateUniqueName(uniqueName);
    RoleDto? role = await _roleService.ReadAsync(id: null, uniqueName, new RequestOptions(cancellationToken));
    return role is null ? NotFound() : Ok(role);
  }

  [HttpPut("{id}")]
  public async Task<ActionResult<RoleDto>> ReplaceAsync(Guid id, [FromBody] CreateOrReplaceRolePayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceRoleResult result = await _roleService.CreateOrReplaceAsync(payload, id, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpGet]
  public async Task<ActionResult<SearchResults<RoleDto>>> SearchAsync([FromQuery] SearchRolesParameters parameters, CancellationToken cancellationToken)
  {
    SearchRolesPayload payload = parameters.ToPayload();
    SearchResults<RoleDto> roles = await _roleService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(roles);
  }

  [HttpPatch("{id}")]
  public async Task<ActionResult<RoleDto>> UpdateAsync(Guid id, [FromBody] UpdateRolePayload payload, CancellationToken cancellationToken)
  {
    RoleDto role = await _roleService.UpdateAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(role);
  }

  private ActionResult<RoleDto> ToActionResult(CreateOrReplaceRoleResult result) => result.Created
    ? CreatedAtRoute(GetByIdRoute, new { id = result.Role.Id }, result.Role)
    : Ok(result.Role);
}
