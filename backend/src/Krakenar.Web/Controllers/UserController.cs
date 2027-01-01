using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Users;
using Krakenar.Web.Models.User;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
public sealed class UserController : ControllerBase
{
  private const string GetByIdRoute = "GetUser";

  private readonly IUserService _userService;

  public UserController(IUserService userService)
  {
    _userService = userService;
  }

  [HttpPut("{id}/roles/{role}")]
  public async Task<ActionResult<UserDto>> AssignRoleAsync(Guid id, string role, CancellationToken cancellationToken)
  {
    QueryParameterValidator.ValidateIdOrUniqueName(role);
    UserDto user = await _userService.AssignRoleAsync(id, role, new RequestOptions(cancellationToken));
    return Ok(user);
  }

  [HttpPost("authenticate")]
  [EnableRateLimiting(RateLimitingPolicies.Authentication)]
  public async Task<ActionResult<UserDto>> AuthenticateAsync([FromBody] AuthenticateUserPayload payload, CancellationToken cancellationToken)
  {
    UserDto user = await _userService.AuthenticateAsync(payload, new RequestOptions(cancellationToken));
    return Ok(user);
  }

  [HttpPost("{id}/password/change")]
  [EnableRateLimiting(RateLimitingPolicies.Password)]
  public async Task<ActionResult<UserDto>> ChangePasswordAsync(Guid id, [FromBody] ChangeUserPasswordPayload payload, CancellationToken cancellationToken)
  {
    UserDto user = await _userService.ChangePasswordAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(user);
  }

  [HttpPost]
  public async Task<ActionResult<UserDto>> CreateAsync([FromBody] CreateOrReplaceUserPayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceUserResult result = await _userService.CreateOrReplaceAsync(payload, id: null, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}")]
  public async Task<ActionResult<UserDto>> DeleteAsync(Guid id, CancellationToken cancellationToken)
  {
    UserDto user = await _userService.DeleteAsync(id, new RequestOptions(cancellationToken));
    return Ok(user);
  }

  [HttpPost("{id}/disable")]
  public async Task<ActionResult<UserDto>> DisableAsync(Guid id, CancellationToken cancellationToken)
  {
    UserDto user = await _userService.DisableAsync(id, new RequestOptions(cancellationToken));
    return Ok(user);
  }

  [HttpPost("{id}/enable")]
  public async Task<ActionResult<UserDto>> EnableAsync(Guid id, CancellationToken cancellationToken)
  {
    UserDto user = await _userService.EnableAsync(id, new RequestOptions(cancellationToken));
    return Ok(user);
  }

  [HttpGet("{id}", Name = GetByIdRoute)]
  public async Task<ActionResult<UserDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    UserDto? user = await _userService.ReadAsync(id, uniqueName: null, customIdentifier: null, new RequestOptions(cancellationToken));
    return user is null ? NotFound() : Ok(user);
  }

  [HttpGet("name:{uniqueName}")]
  public async Task<ActionResult<UserDto>> ReadAsync(string uniqueName, CancellationToken cancellationToken)
  {
    QueryParameterValidator.ValidateUniqueNameOrEmailAddress(uniqueName);
    UserDto? user = await _userService.ReadAsync(id: null, uniqueName, customIdentifier: null, new RequestOptions(cancellationToken));
    return user is null ? NotFound() : Ok(user);
  }

  [HttpGet("identifier/key:{key}/value:{value}")]
  public async Task<ActionResult<UserDto>> ReadAsync(string key, string value, CancellationToken cancellationToken)
  {
    QueryParameterValidator.ValidateIdentifier(key);
    QueryParameterValidator.ValidateCustomIdentifierValue(value);

    UserDto? user = await _userService.ReadAsync(id: null, uniqueName: null, new CustomIdentifierDto(key, value), new RequestOptions(cancellationToken));
    return user is null ? NotFound() : Ok(user);
  }

  [HttpGet]
  public async Task<ActionResult<SearchResults<UserDto>>> SearchAsync([FromQuery] SearchUsersParameters parameters, CancellationToken cancellationToken)
  {
    SearchUsersPayload payload = parameters.ToPayload();
    SearchResults<UserDto> users = await _userService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(users);
  }

  [HttpPut("{id}")]
  public async Task<ActionResult<UserDto>> ReplaceAsync(Guid id, [FromBody] CreateOrReplaceUserPayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceUserResult result = await _userService.CreateOrReplaceAsync(payload, id, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}/identifiers/key:{key}")]
  public async Task<ActionResult<UserDto>> RemoveIdentifierAsync(Guid id, string key, CancellationToken cancellationToken)
  {
    QueryParameterValidator.ValidateIdentifier(key);
    UserDto user = await _userService.RemoveIdentifierAsync(id, key, new RequestOptions(cancellationToken));
    return Ok(user);
  }

  [HttpPost("{id}/password/reset")]
  [EnableRateLimiting(RateLimitingPolicies.Password)]
  public async Task<ActionResult<UserDto>> ResetPasswordAsync(Guid id, [FromBody] ResetUserPasswordPayload payload, CancellationToken cancellationToken)
  {
    UserDto user = await _userService.ResetPasswordAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(user);
  }

  [HttpPut("{id}/identifiers/key:{key}")]
  public async Task<ActionResult<UserDto>> SaveIdentifierAsync(Guid id, string key, [FromBody] SaveUserIdentifierPayload payload, CancellationToken cancellationToken)
  {
    QueryParameterValidator.ValidateIdentifier(key);
    UserDto user = await _userService.SaveIdentifierAsync(id, key, payload, new RequestOptions(cancellationToken));
    return Ok(user);
  }

  [HttpPost("{id}/sign/out")]
  public async Task<ActionResult<UserDto>> SignOutAsync(Guid id, CancellationToken cancellationToken)
  {
    UserDto user = await _userService.SignOutAsync(id, new RequestOptions(cancellationToken));
    return Ok(user);
  }

  [HttpDelete("{id}/roles/{role}")]
  public async Task<ActionResult<UserDto>> UnassignAsync(Guid id, string role, CancellationToken cancellationToken)
  {
    QueryParameterValidator.ValidateIdOrUniqueName(role);
    UserDto user = await _userService.UnassignAsync(id, role, new RequestOptions(cancellationToken));
    return Ok(user);
  }

  [HttpPatch("{id}")]
  public async Task<ActionResult<UserDto>> UpdateAsync(Guid id, [FromBody] UpdateUserPayload payload, CancellationToken cancellationToken)
  {
    UserDto user = await _userService.UpdateAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(user);
  }

  private ActionResult<UserDto> ToActionResult(CreateOrReplaceUserResult result) => result.Created
    ? CreatedAtRoute(GetByIdRoute, new { id = result.User.Id }, result.User)
    : Ok(result.User);
}
