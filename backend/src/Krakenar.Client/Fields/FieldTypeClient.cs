using Krakenar.Client.Search;
using Krakenar.Contracts;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Search;

namespace Krakenar.Client.Fields;

internal sealed class FieldTypeClient : KrakenarClient, IFieldTypeService
{
  private const string BasePath = "/api/fields/types";

  public FieldTypeClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<CreateOrReplaceFieldTypeResult> CreateOrReplaceAsync(CreateOrReplaceFieldTypePayload payload, Guid? id, IRequestOptions? options)
  {
    ApiResult<FieldTypeDto> result = id.HasValue
      ? await PutAsync<FieldTypeDto>(GetPath(id), payload, options)
      : await PostAsync<FieldTypeDto>(GetPath(), payload, options);
    return new CreateOrReplaceFieldTypeResult(result.GetValue(), result.StatusCode == HttpStatusCode.Created);
  }

  public async Task<FieldTypeDto> DeleteAsync(Guid id, IRequestOptions? options)
  {
    return (await DeleteAsync<FieldTypeDto>(GetPath(id), options)).GetValue();
  }

  public async Task<FieldTypeDto?> ReadAsync(Guid? id, string? uniqueName, IRequestOptions? options)
  {
    Dictionary<Guid, FieldTypeDto> fieldTypes = new(capacity: 2);

    if (id.HasValue)
    {
      FieldTypeDto? fieldType = (await GetAsync<FieldTypeDto>(GetPath(id), options)).Value;
      if (fieldType is not null)
      {
        fieldTypes[fieldType.Id] = fieldType;
      }
    }

    if (!string.IsNullOrWhiteSpace(uniqueName))
    {
      FieldTypeDto? fieldType = (await GetAsync<FieldTypeDto>(new Uri($"{BasePath}/name:{uniqueName}", UriKind.Relative), options)).Value;
      if (fieldType is not null)
      {
        fieldTypes[fieldType.Id] = fieldType;
      }
    }

    if (fieldTypes.Count > 1)
    {
      throw TooManyResultsException<FieldTypeDto>.ExpectedSingle(fieldTypes.Count);
    }

    return fieldTypes.Values.SingleOrDefault();
  }

  public async Task<SearchResults<FieldTypeDto>> SearchAsync(SearchFieldTypesPayload payload, IRequestOptions? options)
  {
    Dictionary<string, List<object?>> parameters = payload.ToQueryParameters();
    if (payload.DataType.HasValue)
    {
      parameters["type"] = [payload.DataType.Value];
    }
    return (await GetAsync<SearchResults<FieldTypeDto>>(new Uri($"{BasePath}?{parameters.ToQueryString()}", UriKind.Relative), options)).GetValue();
  }

  public async Task<FieldTypeDto> UpdateAsync(Guid id, UpdateFieldTypePayload payload, IRequestOptions? options)
  {
    return (await PatchAsync<FieldTypeDto>(GetPath(id), payload, options)).GetValue();
  }

  private static Uri GetPath(Guid? id = null) => new(id.HasValue ? $"{BasePath}/{id}" : BasePath, UriKind.Relative);
}
