using FluentValidation;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Search;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Fields.Validators;

namespace Krakenar.Core.Fields.Queries;

public sealed record SearchFieldTypesQuery(SearchFieldTypesPayload Payload) : IQuery<SearchResults<FieldTypeDto>>;

internal sealed class SearchFieldTypesQueryHandler : IQueryHandler<SearchFieldTypesQuery, SearchResults<FieldTypeDto>>
{
  private readonly IFieldTypeQuerier _fieldTypeQuerier;

  public SearchFieldTypesQueryHandler(IFieldTypeQuerier fieldTypeQuerier)
  {
    _fieldTypeQuerier = fieldTypeQuerier;
  }

  public async Task<SearchResults<FieldTypeDto>> HandleAsync(SearchFieldTypesQuery query, CancellationToken cancellationToken)
  {
    SearchFieldTypesPayload payload = query.Payload;
    new SearchFieldTypesValidator().ValidateAndThrow(payload);

    return await _fieldTypeQuerier.SearchAsync(payload, cancellationToken);
  }
}
