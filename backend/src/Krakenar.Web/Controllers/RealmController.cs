using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Search;
using Krakenar.Web.Models.Realm;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/realms")]
public class RealmController : ControllerBase
{
  protected virtual IRealmService RealmService { get; }

  public RealmController(IRealmService realmService)
  {
    RealmService = realmService;
  }

  [HttpPost]
  public virtual async Task<ActionResult<RealmDto>> CreateAsync([FromBody] CreateOrReplaceRealmPayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceRealmResult result = await RealmService.CreateOrReplaceAsync(payload, id: null, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}")]
  public virtual async Task<ActionResult<RealmDto>> DeleteAsync(Guid id, CancellationToken cancellationToken)
  {
    RealmDto realm = await RealmService.DeleteAsync(id, new RequestOptions(cancellationToken));
    return Ok(realm);
  }

  [HttpGet("{id}")]
  public virtual async Task<ActionResult<RealmDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    RealmDto? realm = await RealmService.ReadAsync(id, uniqueSlug: null, new RequestOptions(cancellationToken));
    return realm is null ? NotFound() : Ok(realm);
  }

  [HttpGet("slug:{uniqueSlug}")]
  public virtual async Task<ActionResult<RealmDto>> ReadAsync(string uniqueSlug, CancellationToken cancellationToken)
  {
    RealmDto? realm = await RealmService.ReadAsync(id: null, uniqueSlug, new RequestOptions(cancellationToken));
    return realm is null ? NotFound() : Ok(realm);
  }

  [HttpPut("{id}")]
  public virtual async Task<ActionResult<RealmDto>> ReplaceAsync(Guid id, [FromBody] CreateOrReplaceRealmPayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceRealmResult result = await RealmService.CreateOrReplaceAsync(payload, id, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpPost("{id}/signing-key/rotate")]
  public virtual async Task<ActionResult<RealmDto>> RotateSigningKeyAsync(Guid id, CancellationToken cancellationToken)
  {
    RealmDto realm = await RealmService.RotateSigningKeyAsync(id, new RequestOptions(cancellationToken));
    return Ok(realm);
  }

  [HttpGet]
  public virtual async Task<ActionResult<SearchResults<RealmDto>>> SearchAsync([FromQuery] SearchRealmsParameters parameters, CancellationToken cancellationToken)
  {
    SearchRealmsPayload payload = parameters.ToPayload();
    SearchResults<RealmDto> realms = await RealmService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(realms);
  }

  [HttpPatch("{id}")]
  public virtual async Task<ActionResult<RealmDto>> UpdateAsync(Guid id, [FromBody] UpdateRealmPayload payload, CancellationToken cancellationToken)
  {
    RealmDto realm = await RealmService.UpdateAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(realm);
  }

  protected virtual ActionResult<RealmDto> ToActionResult(CreateOrReplaceRealmResult result)
  {
    if (result.Created)
    {
      Uri location = new($"{Request.Scheme}://{Request.Host}/api/realms/{result.Realm.Id}", UriKind.Absolute);
      return Created(location, result.Realm);
    }

    return Ok(result.Realm);
  }
}
