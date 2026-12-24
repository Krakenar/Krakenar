using Krakenar.Client.Search;
using Krakenar.Contracts;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Templates;

namespace Krakenar.Client.Templates;

internal sealed class TemplateClient : KrakenarClient, ITemplateService
{
  private const string BasePath = "/api/templates";

  public TemplateClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<CreateOrReplaceTemplateResult> CreateOrReplaceAsync(CreateOrReplaceTemplatePayload payload, Guid? id, IRequestOptions? options)
  {
    ApiResult<TemplateDto> result = id.HasValue
      ? await PutAsync<TemplateDto>(GetPath(id), payload, options)
      : await PostAsync<TemplateDto>(GetPath(), payload, options);
    return new CreateOrReplaceTemplateResult(result.GetValue(), result.StatusCode == HttpStatusCode.Created);
  }

  public async Task<TemplateDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    return (await DeleteAsync<TemplateDto>(GetPath(id), options)).GetValue();
  }

  public async Task<TemplateDto?> ReadAsync(Guid? id, string? uniqueName, IRequestOptions? options)
  {
    Dictionary<Guid, TemplateDto> templates = new(capacity: 2);

    if (id.HasValue)
    {
      TemplateDto? template = (await GetAsync<TemplateDto>(GetPath(id), options)).Value;
      if (template is not null)
      {
        templates[template.Id] = template;
      }
    }

    if (!string.IsNullOrWhiteSpace(uniqueName))
    {
      TemplateDto? template = (await GetAsync<TemplateDto>(new Uri($"{BasePath}/name:{uniqueName}", UriKind.Relative), options)).Value;
      if (template is not null)
      {
        templates[template.Id] = template;
      }
    }

    if (templates.Count > 1)
    {
      throw TooManyResultsException<TemplateDto>.ExpectedSingle(templates.Count);
    }

    return templates.Values.SingleOrDefault();
  }

  public async Task<SearchResults<TemplateDto>> SearchAsync(SearchTemplatesPayload payload, IRequestOptions? options)
  {
    Dictionary<string, List<object?>> parameters = payload.ToQueryParameters();
    if (!string.IsNullOrWhiteSpace(payload.ContentType))
    {
      parameters["type"] = [payload.ContentType];
    }
    return (await GetAsync<SearchResults<TemplateDto>>(new Uri($"{BasePath}?{parameters.ToQueryString()}", UriKind.Relative), options)).GetValue();
  }

  public async Task<TemplateDto> UpdateAsync(Guid id, UpdateTemplatePayload payload, IRequestOptions? options)
  {
    return (await PatchAsync<TemplateDto>(GetPath(id), payload, options)).GetValue();
  }

  private static Uri GetPath(Guid? id = null) => new(id.HasValue ? $"{BasePath}/{id}" : BasePath, UriKind.Relative);
}
