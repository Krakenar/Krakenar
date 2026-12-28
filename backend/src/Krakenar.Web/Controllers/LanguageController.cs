using Krakenar.Contracts;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Search;
using Krakenar.Core.Localization;
using Krakenar.Web.Models.Language;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/languages")]
public sealed class LanguageController : ControllerBase
{
  private const string GetByIdRoute = "GetLanguage";

  private readonly ILanguageService _languageService;

  public LanguageController(ILanguageService languageService)
  {
    _languageService = languageService;
  }

  [HttpPost]
  public async Task<ActionResult<LanguageDto>> CreateAsync([FromBody] CreateOrReplaceLanguagePayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceLanguageResult result = await _languageService.CreateOrReplaceAsync(payload, id: null, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpDelete("{id}")]
  public async Task<ActionResult<LanguageDto>> DeleteAsync(Guid id, CancellationToken cancellationToken)
  {
    LanguageDto language = await _languageService.DeleteAsync(id, new RequestOptions(cancellationToken));
    return Ok(language);
  }

  [HttpGet("{id}", Name = GetByIdRoute)]
  public async Task<ActionResult<LanguageDto>> ReadAsync(Guid id, CancellationToken cancellationToken)
  {
    LanguageDto? language = await _languageService.ReadAsync(id, locale: null, isDefault: false, new RequestOptions(cancellationToken));
    return language is null ? NotFound() : Ok(language);
  }

  [HttpGet("locale:{locale}")]
  public async Task<ActionResult<LanguageDto>> ReadAsync([MaxLength(Locale.MaximumLength)] string locale, CancellationToken cancellationToken)
  {
    LanguageDto? language = await _languageService.ReadAsync(id: null, locale, isDefault: false, new RequestOptions(cancellationToken));
    return language is null ? NotFound() : Ok(language);
  }

  [HttpGet("default")]
  public async Task<ActionResult<LanguageDto>> ReadDefaultAsync(CancellationToken cancellationToken)
  {
    LanguageDto? language = await _languageService.ReadAsync(id: null, locale: null, isDefault: true, new RequestOptions(cancellationToken));
    return language is null ? NotFound() : Ok(language);
  }

  [HttpPut("{id}")]
  public async Task<ActionResult<LanguageDto>> ReplaceAsync(Guid id, [FromBody] CreateOrReplaceLanguagePayload payload, CancellationToken cancellationToken)
  {
    CreateOrReplaceLanguageResult result = await _languageService.CreateOrReplaceAsync(payload, id, new RequestOptions(cancellationToken));
    return ToActionResult(result);
  }

  [HttpGet]
  public async Task<ActionResult<SearchResults<LanguageDto>>> SearchAsync([FromQuery] SearchLanguagesParameters parameters, CancellationToken cancellationToken)
  {
    SearchLanguagesPayload payload = parameters.ToPayload();
    SearchResults<LanguageDto> languages = await _languageService.SearchAsync(payload, new RequestOptions(cancellationToken));
    return Ok(languages);
  }

  [HttpPut("{id}/default")]
  public async Task<ActionResult<LanguageDto>> SetDefaultAsync(Guid id, CancellationToken cancellationToken)
  {
    LanguageDto language = await _languageService.SetDefaultAsync(id, new RequestOptions(cancellationToken));
    return Ok(language);
  }

  [HttpPatch("{id}/translations")]
  public async Task<ActionResult<LanguageDto>> UpdateTranslationsAsync(Guid id, [FromBody] UpdateLanguageTranslationsPayload payload, CancellationToken cancellationToken)
  {
    LanguageDto language = await _languageService.UpdateTranslationsAsync(id, payload, new RequestOptions(cancellationToken));
    return Ok(language);
  }

  private ActionResult<LanguageDto> ToActionResult(CreateOrReplaceLanguageResult result) => result.Created
    ? CreatedAtRoute(GetByIdRoute, new { id = result.Language.Id }, result.Language)
    : Ok(result.Language);
}
