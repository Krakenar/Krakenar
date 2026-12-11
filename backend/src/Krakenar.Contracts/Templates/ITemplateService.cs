using Krakenar.Contracts.Search;

namespace Krakenar.Contracts.Templates;

public interface ITemplateService
{
  Task<CreateOrReplaceTemplateResult> CreateOrReplaceAsync(CreateOrReplaceTemplatePayload payload, Guid? id = null, IRequestOptions? options = null);
  Task<TemplateDto> DeleteAsync(Guid id, IRequestOptions? options = null);
  Task<TemplateDto?> ReadAsync(Guid? id = null, string? uniqueName = null, IRequestOptions? options = null);
  Task<SearchResults<TemplateDto>> SearchAsync(SearchTemplatesPayload payload, IRequestOptions? options = null);
  Task<TemplateDto> UpdateAsync(Guid id, UpdateTemplatePayload payload, IRequestOptions? options = null);
}
