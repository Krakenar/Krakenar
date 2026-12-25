using Krakenar.Core;
using Krakenar.Core.Messages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Krakenar.Infrastructure.Messages;

public interface IMessageWorker
{
  Task ProcessAsync(CancellationToken cancellationToken = default);
}

internal sealed class MessageWorker : IMessageWorker
{
  private const int BatchSize = 10;

  private readonly ILogger<MessageWorker> _logger;
  private readonly IMessageQuerier _messageQuerier;
  private readonly IServiceScopeFactory _serviceScopeFactory;

  public MessageWorker(ILogger<MessageWorker> logger, IMessageQuerier messageQuerier, IServiceScopeFactory serviceScopeFactory)
  {
    _logger = logger;
    _messageQuerier = messageQuerier;
    _serviceScopeFactory = serviceScopeFactory;
  }

  public async Task ProcessAsync(CancellationToken cancellationToken)
  {
    IReadOnlyCollection<MessageId> messageIds = await _messageQuerier.FindDuePendingIdsAsync(BatchSize, cancellationToken);
    foreach (MessageId messageId in messageIds)
    {
      cancellationToken.ThrowIfCancellationRequested();

      try
      {
        using IServiceScope scope = _serviceScopeFactory.CreateScope();
        IMessageProcessor processor = scope.ServiceProvider.GetRequiredService<IMessageProcessor>();
        await processor.ProcessAsync(messageId, cancellationToken);
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
        throw;
      }
      catch (Exception exception)
      {
        KrakenarActivity.Fail(Activity.Current, exception);
        _logger.LogError(exception, "An exception occurred while processing message 'Id={MessageId}'.", messageId);
      }
    }
  }
}
