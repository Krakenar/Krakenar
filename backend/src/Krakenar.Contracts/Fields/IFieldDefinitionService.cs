using Krakenar.Contracts.Contents;

namespace Krakenar.Contracts.Fields;

public interface IFieldDefinitionService
{
  Task<ContentTypeDto> CreateOrReplaceAsync(Guid contentTypeId, CreateOrReplaceFieldDefinitionPayload payload, Guid? fieldId = null, IRequestOptions? options = null);
  Task<ContentTypeDto> DeleteAsync(Guid contentTypeId, Guid fieldId, IRequestOptions? options = null);
  Task<ContentTypeDto> SwitchAsync(Guid contentTypeId, SwitchFieldDefinitionsPayload payload, IRequestOptions? options = null);
  Task<ContentTypeDto> UpdateAsync(Guid contentTypeId, Guid fieldId, UpdateFieldDefinitionPayload payload, IRequestOptions? options = null);
}
