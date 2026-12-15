using Krakenar.Contracts.Messages;
using Logitar.CQRS;

namespace Krakenar.Core.Messages.Queries;

public sealed record ReadMessageQuery(Guid Id) : IQuery<MessageDto?>;

internal sealed class ReadMessageQueryHandler : IQueryHandler<ReadMessageQuery, MessageDto?>
{
  private readonly IMessageQuerier _messageQuerier;

  public ReadMessageQueryHandler(IMessageQuerier messageQuerier)
  {
    _messageQuerier = messageQuerier;
  }

  public async Task<MessageDto?> HandleAsync(ReadMessageQuery query, CancellationToken cancellationToken)
  {
    return await _messageQuerier.ReadAsync(query.Id, cancellationToken); // TODO(fpion): decrypt variables & body text
  }
}
