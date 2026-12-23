using Krakenar.Client.Search;
using Krakenar.Contracts;
using Krakenar.Contracts.Localization;
using Krakenar.Contracts.Search;

namespace Krakenar.Client.Localization;

internal sealed class LanguageClient : KrakenarClient, ILanguageService
{
  private const string BasePath = "/api/languages";

  public LanguageClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<CreateOrReplaceLanguageResult> CreateOrReplaceAsync(CreateOrReplaceLanguagePayload payload, Guid? id, IRequestOptions? options)
  {
    ApiResult<LanguageDto> result = id.HasValue
      ? await PutAsync<LanguageDto>(GetPath(id), payload, options)
      : await PostAsync<LanguageDto>(GetPath(), payload, options);
    return new CreateOrReplaceLanguageResult(result.GetValue(), result.StatusCode == HttpStatusCode.Created);
  }

  public async Task<LanguageDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    return (await DeleteAsync<LanguageDto>(GetPath(id), options)).GetValue();
  }

  public async Task<LanguageDto?> ReadAsync(Guid? id, string? locale, bool isDefault, IRequestOptions? options)
  {
    Dictionary<Guid, LanguageDto> languages = new(capacity: 3);

    if (id.HasValue)
    {
      LanguageDto? language = (await GetAsync<LanguageDto>(GetPath(id), options)).Value;
      if (language is not null)
      {
        languages[language.Id] = language;
      }
    }

    if (!string.IsNullOrWhiteSpace(locale))
    {
      LanguageDto? language = (await GetAsync<LanguageDto>(new Uri($"{BasePath}/locale:{locale}", UriKind.Relative), options)).Value;
      if (language is not null)
      {
        languages[language.Id] = language;
      }
    }

    if (isDefault)
    {
      LanguageDto? language = (await GetAsync<LanguageDto>(new Uri($"{BasePath}/default", UriKind.Relative), options)).Value;
      if (language is not null)
      {
        languages[language.Id] = language;
      }
    }

    if (languages.Count > 1)
    {
      throw TooManyResultsException<LanguageDto>.ExpectedSingle(languages.Count);
    }

    return languages.Values.SingleOrDefault();
  }

  public async Task<SearchResults<LanguageDto>> SearchAsync(SearchLanguagesPayload payload, IRequestOptions? options)
  {
    return (await GetAsync<SearchResults<LanguageDto>>(new Uri($"{BasePath}?{payload.ToQueryParameters().ToQueryString()}", UriKind.Relative), options)).GetValue();
  }

  public async Task<LanguageDto> SetDefaultAsync(Guid id, IRequestOptions? options)
  {
    return (await PutAsync<LanguageDto>(new Uri($"{GetPath(id)}/default", UriKind.Relative), payload: null, options)).GetValue();
  }

  public async Task<LanguageDto> UpdateTranslationsAsync(Guid id, UpdateLanguageTranslationsPayload payload, IRequestOptions? options)
  {
    return (await PatchAsync<LanguageDto>(new Uri($"{GetPath(id)}/translations", UriKind.Relative), payload, options)).GetValue();
  }

  private static Uri GetPath(Guid? id = null) => new(id.HasValue ? $"{BasePath}/{id}" : BasePath, UriKind.Relative);
}
