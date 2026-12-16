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
public class RoleController : ControllerBase
{
  protected virtual IRoleService RoleService { get; }

  public RoleController(IRoleService roleService)
  {
    RoleService = roleService;
  }

  [HttpPost]
  public virtual async Task<ActionResult<RoleDto>> CreateAsync([FromBody] CreateOrReplaceRolePayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceRoleResult result = await RoleService.CreateOrReplaceAsync(payload, id: null, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}")]
  public virtual async Task<ActionResult<RoleDto>> DeleteAsync(Guid id, CancellationToken cancellationToken)
  {
    RoleDto role = await RoleService.DeleteAsync(id, new RequestOptions(cancellationToken));
    return Ok(role);
  }

  [HttpGet("{id}")]
  public virtual async Task<ActionResult<RoleDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    RoleDto? role = await RoleService.ReadAsync(id, uniqueName: null, new RequestOptions(cancellationToken));
    return role is null ? NotFound() : Ok(role);
  }

  [HttpGet("name:{uniqueName}")]
  public virtual async Task<ActionResult<RoleDto>> ReadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    RoleDto? role = await RoleService.ReadAsync(id: null, uniqueName, new RequestOptions(cancellationToken));
    return role is null ? NotFound() : Ok(role);
  }

  [HttpPut("{id}")]
  public virtual async Task<ActionResult<RoleDto>> ReplaceAsync(Guid id, [FromBody] CreateOrReplaceRolePayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceRoleResult result = await RoleService.CreateOrReplaceAsync(payload, id, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpGet]
  public virtual async Task<ActionResult<SearchResults<RoleDto>>> SearchAsync([FromQuery] SearchRolesParameters parameters, CancellationToken cancellationToken)
  {
    SearchRolesPayload payload = parameters.ToPayload();
    SearchResults<RoleDto> roles = await RoleService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(roles);
  }

  [HttpPatch("{id}")]
  public virtual async Task<ActionResult<RoleDto>> UpdateAsync(Guid id, [FromBody] UpdateRolePayload payload, CancellationToken cancellationToken)
  {
    RoleDto role = await RoleService.UpdateAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(role);
  }

  protected virtual ActionResult<RoleDto> ToActionResult(CreateOrReplaceRoleResult result)
  {
    if (result.Created)
    {
      Uri location = new($"{Request.Scheme}://{Request.Host}/api/roles/{result.Role.Id}", UriKind.Absolute);
      return Created(location, result.Role);
    }

    return Ok(result.Role);
  }
}
