using FluentValidation;
using Krakenar.Contracts.ApiKeys;
using Krakenar.Contracts.Search;
using Krakenar.Core.ApiKeys.Validators;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.ApiKeys.Queries;

public sealed record SearchApiKeysQuery(SearchApiKeysPayload Payload) : IQuery<SearchResults<ApiKeyDto>>;

internal sealed class SearchApiKeysQueryHandler : IQueryHandler<SearchApiKeysQuery, SearchResults<ApiKeyDto>>
{
  private readonly IApiKeyQuerier _apiKeyQuerier;

  public SearchApiKeysQueryHandler(IApiKeyQuerier apiKeyQuerier)
  {
    _apiKeyQuerier = apiKeyQuerier;
  }

  public async Task<SearchResults<ApiKeyDto>> HandleAsync(SearchApiKeysQuery query, CancellationToken cancellationToken)
  {
    SearchApiKeysPayload payload = query.Payload;
    new SearchApiKeysValidator().ValidateAndThrow(payload);

    return await _apiKeyQuerier.SearchAsync(payload, cancellationToken);
  }
}
