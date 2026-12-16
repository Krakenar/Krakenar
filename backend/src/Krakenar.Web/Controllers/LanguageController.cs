using Krakenar.Contracts;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Search;
using Krakenar.Web.Models.Language;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/languages")]
public class LanguageController : ControllerBase
{
  protected virtual ILanguageService LanguageService { get; }

  public LanguageController(ILanguageService languageService)
  {
    LanguageService = languageService;
  }

  [HttpPost]
  public virtual async Task<ActionResult<LanguageDto>> CreateAsync([FromBody] CreateOrReplaceLanguagePayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceLanguageResult result = await LanguageService.CreateOrReplaceAsync(payload, id: null, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}")]
  public virtual async Task<ActionResult<LanguageDto>> DeleteAsync(Guid id, CancellationToken cancellationToken)
  {
    LanguageDto language = await LanguageService.DeleteAsync(id, new RequestOptions(cancellationToken));
    return Ok(language);
  }

  [HttpGet("{id}")]
  public virtual async Task<ActionResult<LanguageDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    LanguageDto? language = await LanguageService.ReadAsync(id, locale: null, isDefault: false, new RequestOptions(cancellationToken));
    return language is null ? NotFound() : Ok(language);
  }

  [HttpGet("locale:{locale}")]
  public virtual async Task<ActionResult<LanguageDto>> ReadAsync(string locale, CancellationToken cancellationToken)
  {
    LanguageDto? language = await LanguageService.ReadAsync(id: null, locale, isDefault: false, new RequestOptions(cancellationToken));
    return language is null ? NotFound() : Ok(language);
  }

  [HttpGet("default")]
  public virtual async Task<ActionResult<LanguageDto>> ReadDefaultAsync(CancellationToken cancellationToken)
  {
    LanguageDto? language = await LanguageService.ReadAsync(id: null, locale: null, isDefault: true, new RequestOptions(cancellationToken));
    return language is null ? NotFound() : Ok(language);
  }

  [HttpPut("{id}")]
  public virtual async Task<ActionResult<LanguageDto>> ReplaceAsync(Guid id, [FromBody] CreateOrReplaceLanguagePayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceLanguageResult result = await LanguageService.CreateOrReplaceAsync(payload, id, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpGet]
  public virtual async Task<ActionResult<SearchResults<LanguageDto>>> SearchAsync([FromQuery] SearchLanguagesParameters parameters, CancellationToken cancellationToken)
  {
    SearchLanguagesPayload payload = parameters.ToPayload();
    SearchResults<LanguageDto> languages = await LanguageService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(languages);
  }

  [HttpPut("{id}/default")]
  public virtual async Task<ActionResult<LanguageDto>> SetDefaultAsync(Guid id, CancellationToken cancellationToken)
  {
    LanguageDto language = await LanguageService.SetDefaultAsync(id, new RequestOptions(cancellationToken));
    return Ok(language);
  }

  [HttpPatch("{id}/translations")]
  public virtual async Task<ActionResult<LanguageDto>> UpdateTranslationsAsync(Guid id, [FromBody] UpdateLanguageTranslationsPayload payload, CancellationToken cancellationToken)
  {
    LanguageDto language = await LanguageService.UpdateTranslationsAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(language);
  }

  protected virtual ActionResult<LanguageDto> ToActionResult(CreateOrReplaceLanguageResult result)
  {
    if (result.Created)
    {
      Uri location = new($"{Request.Scheme}://{Request.Host}/api/languages/{result.Language.Id}", UriKind.Absolute);
      return Created(location, result.Language);
    }

    return Ok(result.Language);
  }
}
