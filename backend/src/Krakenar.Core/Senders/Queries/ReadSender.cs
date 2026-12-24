using Krakenar.Contracts;
using Krakenar.Contracts.Senders;
using Krakenar.Core.Cqrs;

namespace Krakenar.Core.Senders.Queries;

public sealed record ReadSenderQuery(Guid? Id, SenderKind? Kind) : IQuery<SenderDto?>;

internal sealed class ReadSenderQueryHandler : IQueryHandler<ReadSenderQuery, SenderDto?>
{
  private readonly ISenderQuerier _senderQuerier;

  public ReadSenderQueryHandler(ISenderQuerier senderQuerier)
  {
    _senderQuerier = senderQuerier;
  }

  public async Task<SenderDto?> HandleAsync(ReadSenderQuery query, CancellationToken cancellationToken)
  {
    Dictionary<Guid, SenderDto> senders = new(capacity: 2);

    if (query.Id.HasValue)
    {
      SenderDto? sender = await _senderQuerier.ReadAsync(query.Id.Value, cancellationToken);
      if (sender is not null)
      {
        senders[sender.Id] = sender;
      }
    }

    if (query.Kind.HasValue)
    {
      SenderDto? sender = await _senderQuerier.ReadDefaultAsync(query.Kind.Value, cancellationToken);
      if (sender is not null)
      {
        senders[sender.Id] = sender;
      }
    }

    if (senders.Count > 1)
    {
      throw TooManyResultsException<SenderDto>.ExpectedSingle(senders.Count);
    }

    return senders.Values.SingleOrDefault();
  }
}
