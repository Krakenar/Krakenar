using FluentValidation;
using Krakenar.Contracts.Messages;
using Krakenar.Contracts.Search;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Messages.Validators;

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

    SearchResults<MessageDto> messages = await _messageQuerier.SearchAsync(payload, cancellationToken);
    foreach (MessageDto message in messages.Items)
    {
      message.Variables.Clear();

      message.Body.Text = string.Empty;
    }
    return messages;
  }
}
