using Krakenar.Contracts;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;

namespace Krakenar.Client.Fields;

internal sealed class FieldDefinitionClient : KrakenarClient, IFieldDefinitionService
{
  public FieldDefinitionClient(HttpClient httpClient, KrakenarSettings settings) : base(httpClient, settings)
  {
  }

  public async Task<ContentTypeDto> CreateOrReplaceAsync(Guid contentTypeId, CreateOrReplaceFieldDefinitionPayload payload, Guid? fieldId, IRequestOptions? options)
  {
    ApiResult<ContentTypeDto> result = fieldId.HasValue
      ? await PutAsync<ContentTypeDto>(GetPath(contentTypeId, fieldId), payload, options)
      : await PostAsync<ContentTypeDto>(GetPath(contentTypeId), payload, options);
    return result.GetValue();
  }

  public async Task<ContentTypeDto> DeleteAsync(Guid contentTypeId, Guid fieldId, IRequestOptions? options)
  {
    return (await DeleteAsync<ContentTypeDto>(GetPath(contentTypeId, fieldId), options)).GetValue();
  }

  public async Task<ContentTypeDto> SwapAsync(Guid contentTypeId, SwapFieldDefinitionsPayload payload, IRequestOptions? options)
  {
    return (await PostAsync<ContentTypeDto>(new Uri($"{GetPath(contentTypeId)}/swap", UriKind.Relative), payload, options)).GetValue();
  }

  public async Task<ContentTypeDto> UpdateAsync(Guid contentTypeId, Guid fieldId, UpdateFieldDefinitionPayload payload, IRequestOptions? options)
  {
    return (await PatchAsync<ContentTypeDto>(GetPath(contentTypeId, fieldId), payload, options)).GetValue();
  }

  private static Uri GetPath(Guid contentTypeId, Guid? fieldId = null)
    => new(fieldId.HasValue ? $"/api/contents/types/{contentTypeId}/fields/{fieldId}" : $"/api/contents/types/{contentTypeId}/fields", UriKind.Relative);
}
