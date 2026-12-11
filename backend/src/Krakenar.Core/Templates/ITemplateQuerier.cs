using Krakenar.Contracts.Search;
using Krakenar.Contracts.Templates;

namespace Krakenar.Core.Templates;

public interface ITemplateQuerier
{
  Task<TemplateId?> FindIdAsync(string uniqueName, CancellationToken cancellationToken = default);

  Task<TemplateDto> ReadAsync(Template template, CancellationToken cancellationToken = default);
  Task<TemplateDto?> ReadAsync(TemplateId id, CancellationToken cancellationToken = default);
  Task<TemplateDto?> ReadAsync(Guid id, CancellationToken cancellationToken = default);
  Task<TemplateDto?> ReadAsync(string uniqueName, CancellationToken cancellationToken = default);

  Task<SearchResults<TemplateDto>> SearchAsync(SearchTemplatesPayload payload, CancellationToken cancellationToken = default);
}
