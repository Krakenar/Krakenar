using FluentValidation;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Search;
using Krakenar.Core.Messages.Validators;
using Logitar.CQRS;

namespace Krakenar.Core.Messages.Queries;

public sealed record SearchMessagesQuery(SearchMessagesPayload Payload) : IQuery<SearchResults<MessageDto>>;

internal sealed class SearchMessagesQueryHandler : IQueryHandler<SearchMessagesQuery, SearchResults<MessageDto>>
{
  private readonly IMessageQuerier _messageQuerier;

  public SearchMessagesQueryHandler(IMessageQuerier messageQuerier)
  {
    _messageQuerier = messageQuerier;
  }

  public async Task<SearchResults<MessageDto>> HandleAsync(SearchMessagesQuery query, CancellationToken cancellationToken)
  {
    SearchMessagesPayload payload = query.Payload;
    new SearchMessagesValidator().ValidateAndThrow(payload);

    return await _messageQuerier.SearchAsync(payload, cancellationToken); // TODO(fpion): clear encrypted values (null or empty)
  }
}
