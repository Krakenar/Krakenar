using Krakenar.Core.Messages;
using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Infrastructure.Messages;

public interface IMessageWorker
{
  Task ProcessAsync(CancellationToken cancellationToken = default);
}

internal sealed class MessageWorker : IMessageWorker
{
  private const int BatchSize = 10;

  private readonly IMessageQuerier _messageQuerier;
  private readonly IServiceScopeFactory _serviceScopeFactory;

  public MessageWorker(IMessageQuerier messageQuerier, IServiceScopeFactory serviceScopeFactory)
  {
    _messageQuerier = messageQuerier;
    _serviceScopeFactory = serviceScopeFactory;
  }

  public async Task ProcessAsync(CancellationToken cancellationToken)
  {
    IReadOnlyCollection<MessageId> messageIds = await _messageQuerier.FindDuePendingIdsAsync(BatchSize, cancellationToken);
    foreach (MessageId messageId in messageIds)
    {
      cancellationToken.ThrowIfCancellationRequested();

      using IServiceScope scope = _serviceScopeFactory.CreateScope();
      IMessageProcessor processor = scope.ServiceProvider.GetRequiredService<IMessageProcessor>();
      await processor.ProcessAsync(messageId, cancellationToken);
    }
  }
}
