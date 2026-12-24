using Krakenar.Contracts.ApiKeys;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.ApiKeys.Queries;

public sealed record ReadApiKeyQuery(Guid Id) : IQuery<ApiKeyDto?>;

internal sealed class ReadApiKeyQueryHandler : IQueryHandler<ReadApiKeyQuery, ApiKeyDto?>
{
  private readonly IApiKeyQuerier _apiKeyQuerier;

  public ReadApiKeyQueryHandler(IApiKeyQuerier apiKeyQuerier)
  {
    _apiKeyQuerier = apiKeyQuerier;
  }

  public async Task<ApiKeyDto?> HandleAsync(ReadApiKeyQuery query, CancellationToken cancellationToken)
  {
    return await _apiKeyQuerier.ReadAsync(query.Id, cancellationToken);
  }
}
