using Krakenar.Contracts;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Search;
using Krakenar.Core.Realms;
using Krakenar.Web.Models.Realm;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/realms")]
public sealed class RealmController : ControllerBase
{
  private const string GetByIdRoute = "GetRealm";

  private readonly IRealmService _realmService;

  public RealmController(IRealmService realmService)
  {
    _realmService = realmService;
  }

  [HttpPost]
  public async Task<ActionResult<RealmDto>> CreateAsync([FromBody] CreateOrReplaceRealmPayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceRealmResult result = await _realmService.CreateOrReplaceAsync(payload, id: null, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}")]
  public async Task<ActionResult<RealmDto>> DeleteAsync(Guid id, CancellationToken cancellationToken)
  {
    RealmDto realm = await _realmService.DeleteAsync(id, new RequestOptions(cancellationToken));
    return Ok(realm);
  }

  [HttpGet("{id}", Name = GetByIdRoute)]
  public async Task<ActionResult<RealmDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    RealmDto? realm = await _realmService.ReadAsync(id, uniqueSlug: null, new RequestOptions(cancellationToken));
    return realm is null ? NotFound() : Ok(realm);
  }

  [HttpGet("slug:{uniqueSlug}")]
  public async Task<ActionResult<RealmDto>> ReadAsync([MaxLength(Slug.MaximumLength)] string uniqueSlug, CancellationToken cancellationToken)
  {
    RealmDto? realm = await _realmService.ReadAsync(id: null, uniqueSlug, new RequestOptions(cancellationToken));
    return realm is null ? NotFound() : Ok(realm);
  }

  [HttpPut("{id}")]
  public async Task<ActionResult<RealmDto>> ReplaceAsync(Guid id, [FromBody] CreateOrReplaceRealmPayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceRealmResult result = await _realmService.CreateOrReplaceAsync(payload, id, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpPost("{id}/signing-key/rotate")]
  public async Task<ActionResult<RealmDto>> RotateSigningKeyAsync(Guid id, CancellationToken cancellationToken)
  {
    RealmDto realm = await _realmService.RotateSigningKeyAsync(id, new RequestOptions(cancellationToken));
    return Ok(realm);
  }

  [HttpGet]
  public async Task<ActionResult<SearchResults<RealmDto>>> SearchAsync([FromQuery] SearchRealmsParameters parameters, CancellationToken cancellationToken)
  {
    SearchRealmsPayload payload = parameters.ToPayload();
    SearchResults<RealmDto> realms = await _realmService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(realms);
  }

  [HttpPatch("{id}")]
  public async Task<ActionResult<RealmDto>> UpdateAsync(Guid id, [FromBody] UpdateRealmPayload payload, CancellationToken cancellationToken)
  {
    RealmDto realm = await _realmService.UpdateAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(realm);
  }

  private ActionResult<RealmDto> ToActionResult(CreateOrReplaceRealmResult result) => result.Created
    ? CreatedAtRoute(GetByIdRoute, new { id = result.Realm.Id }, result.Realm)
    : Ok(result.Realm);
}
