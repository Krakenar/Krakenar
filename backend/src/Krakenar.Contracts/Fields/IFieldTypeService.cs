using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Fields;

public interface IFieldTypeService
{
  Task<CreateOrReplaceFieldTypeResult> CreateOrReplaceAsync(CreateOrReplaceFieldTypePayload payload, Guid? id = null, IRequestOptions? options = null);
  Task<FieldTypeDto> DeleteAsync(Guid id, IRequestOptions? options = null);
  Task<FieldTypeDto?> ReadAsync(Guid? id = null, string? uniqueName = null, IRequestOptions? options = null);
  Task<SearchResults<FieldTypeDto>> SearchAsync(SearchFieldTypesPayload payload, IRequestOptions? options = null);
  Task<FieldTypeDto> UpdateAsync(Guid id, UpdateFieldTypePayload payload, IRequestOptions? options = null);
}
