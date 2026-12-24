using FluentValidation;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Templates;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Templates.Validators;

namespace Krakenar.Core.Templates.Queries;

public sealed record SearchTemplatesQuery(SearchTemplatesPayload Payload) : IQuery<SearchResults<TemplateDto>>;

internal sealed class SearchTemplatesQueryHandler : IQueryHandler<SearchTemplatesQuery, SearchResults<TemplateDto>>
{
  private readonly ITemplateQuerier _templateQuerier;

  public SearchTemplatesQueryHandler(ITemplateQuerier templateQuerier)
  {
    _templateQuerier = templateQuerier;
  }

  public async Task<SearchResults<TemplateDto>> HandleAsync(SearchTemplatesQuery query, CancellationToken cancellationToken)
  {
    SearchTemplatesPayload payload = query.Payload;
    new SearchTemplatesValidator().ValidateAndThrow(payload);

    return await _templateQuerier.SearchAsync(payload, cancellationToken);
  }
}
