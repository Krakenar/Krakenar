using Krakenar.Contracts.Messages;
using Krakenar.Core.Cqrs;
using Krakenar.Core.Encryption;

namespace Krakenar.Core.Messages.Queries;

public sealed record ReadMessageQuery(Guid Id) : IQuery<MessageDto?>;

internal sealed class ReadMessageQueryHandler : IQueryHandler<ReadMessageQuery, MessageDto?>
{
  private readonly IEncryptionManager _encryptionManager;
  private readonly IMessageQuerier _messageQuerier;

  public ReadMessageQueryHandler(IEncryptionManager encryptionManager, IMessageQuerier messageQuerier)
  {
    _encryptionManager = encryptionManager;
    _messageQuerier = messageQuerier;
  }

  public async Task<MessageDto?> HandleAsync(ReadMessageQuery query, CancellationToken cancellationToken)
  {
    MessageDto? message = await _messageQuerier.ReadAsync(query.Id, cancellationToken);

    if (message is not null)
    {
      foreach (KeyValuePair<string, string> variable in message.Variables.ToArray())
      {
        message.Variables[variable.Key] = _encryptionManager.Decrypt(variable.Value);
      }

      message.Body.Text = _encryptionManager.Decrypt(message.Body.Text);
    }

    return message;
  }
}
