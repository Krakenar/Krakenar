using FluentValidation;
using Krakenar.Contracts.Search;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Senders.Validators;

namespace Krakenar.Core.Senders.Queries;

public sealed record SearchSendersQuery(SearchSendersPayload Payload) : IQuery<SearchResults<SenderDto>>;

internal sealed class SearchSendersQueryHandler : IQueryHandler<SearchSendersQuery, SearchResults<SenderDto>>
{
  private readonly ISenderQuerier _senderQuerier;

  public SearchSendersQueryHandler(ISenderQuerier senderQuerier)
  {
    _senderQuerier = senderQuerier;
  }

  public async Task<SearchResults<SenderDto>> HandleAsync(SearchSendersQuery query, CancellationToken cancellationToken)
  {
    SearchSendersPayload payload = query.Payload;
    new SearchSendersValidator().ValidateAndThrow(payload);

    return await _senderQuerier.SearchAsync(payload, cancellationToken);
  }
}
